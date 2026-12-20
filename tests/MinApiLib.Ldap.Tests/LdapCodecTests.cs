// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Tests;

public class LdapCodecTests
{
    [Fact]
    public void Writes_the_bytes_other_programs_write()
    {
        // ldapsearch -x: an anonymous bind, and the search for the root.
        Assert.Equal("300C020101600702010304008000", Convert.ToHexString(LdapCodec.Encode(new(1, new LdapBindRequest(3, "", ReadOnlyMemory<byte>.Empty)))));
        Assert.Equal("3025020102632004000A01000A0100020100020100010100870B6F626A656374436C6173733000",
            Convert.ToHexString(LdapCodec.Encode(new(2, new LdapSearchRequest("", LdapScope.BaseObject, 0, 0, false, LdapFilter.Any, [])))));
        Assert.Equal("30050201034200", Convert.ToHexString(LdapCodec.Encode(new(3, new LdapUnbindRequest()))));
        Assert.Equal("300C02010161070A010004000400", Convert.ToHexString(LdapCodec.Encode(new(1, new LdapBindResponse(LdapResult.Success)))));
    }

    [Fact]
    public void Every_operation_travels()
    {
        Assert.Equal(new LdapBindResponse(new(LdapResultCode.InvalidCredentials, "dc=x", "no")), Travel(new LdapBindResponse(new(LdapResultCode.InvalidCredentials, "dc=x", "no"))));
        Assert.Equal(new LdapSearchDone(LdapResult.Success), Travel(new LdapSearchDone(LdapResult.Success)));
        Assert.Equal(new LdapAbandonRequest(7), Travel(new LdapAbandonRequest(7)));
        Assert.Equal(["ldap://a", "ldap://b"], Travel(new LdapSearchReference(["ldap://a", "ldap://b"])).Uris);
        foreach (var kind in Enum.GetValues<LdapUpdateKind>())
        {
            Assert.Equal(new LdapUpdateRequest(kind), Travel(new LdapUpdateRequest(kind)));
            Assert.Equal(new LdapUpdateResponse(kind, new(LdapResultCode.UnwillingToPerform)), Travel(new LdapUpdateResponse(kind, new(LdapResultCode.UnwillingToPerform))));
        }

        var extended = Travel(new LdapExtendedResponse(LdapResult.Success, LdapOids.WhoAmI, "dn:cn=x"u8.ToArray()));
        Assert.Equal(LdapOids.WhoAmI, extended.Oid);
        Assert.Equal("dn:cn=x", Encoding.UTF8.GetString(extended.Value!.Value.Span));
        Assert.Null(Travel(new LdapExtendedRequest(LdapOids.StartTls)).Value);

        var entry = Travel(new LdapSearchEntry(new LdapEntry("cn=x", [new("cn", "x", "Ñ"), new("empty", Array.Empty<string>())]))).Entry;
        Assert.Equal("cn=x", entry.Dn);
        Assert.Equal(["x", "Ñ"], entry.Texts("CN"));
        Assert.Null(entry.Text("empty"));
        Assert.Empty(entry.Texts("missing"));
    }

    [Fact]
    public void Controls_travel()
    {
        var message = LdapCodec.Decode(LdapCodec.Encode(new(5, new LdapUnbindRequest(), [LdapControl.PagedResults(50, [1, 2, 3], critical: true), new("1.2.3", false, null)])));

        Assert.True(message.Controls[0].Critical);
        Assert.Equal((50, "010203"), (message.Controls[0].ReadPagedResults().Size, Convert.ToHexString(message.Controls[0].ReadPagedResults().Cookie)));
        Assert.Equal(new LdapControl("1.2.3", false, null), message.Controls[1]);
    }

    [Fact]
    public void Takes_messages_as_they_arrive()
    {
        var one = LdapCodec.Encode(new(1, new LdapBindRequest(3, "cn=" + new string('x', 300), "secret"u8.ToArray())));
        var two = LdapCodec.Encode(new(2, new LdapUnbindRequest()));
        for (var length = 0; length < one.Length; length++)
        {
            var part = new ReadOnlySequence<byte>(one, 0, length);
            Assert.False(LdapCodec.TryTake(ref part, 1000, out _));
        }

        var buffer = new ReadOnlySequence<byte>([.. one, .. two]);
        Assert.True(LdapCodec.TryTake(ref buffer, 1000, out var first));
        Assert.Equal(one, first.ToArray());
        Assert.True(LdapCodec.TryTake(ref buffer, 1000, out var second));
        Assert.Equal(two, second.ToArray());
        Assert.True(buffer.IsEmpty);
    }

    [Theory]
    [InlineData("474554202F")] // GET /
    [InlineData("3080")] // without a length
    [InlineData("3085FFFFFFFFFF")]
    [InlineData("3084FFFFFFFF")] // 4 GB
    [InlineData("30820401")] // longer than the limit
    public void Refuses_what_it_should_not_wait_for(string hex)
    {
        var error = Assert.Throws<LdapException>(() =>
        {
            var buffer = new ReadOnlySequence<byte>(Convert.FromHexString(hex));
            LdapCodec.TryTake(ref buffer, 1024, out _);
        });

        Assert.Equal(LdapResultCode.ProtocolError, error.ResultCode);
    }

    [Fact]
    public void Damaged_messages_are_protocol_errors_and_nothing_else()
    {
        var random = new Random(20260101);
        byte[][] messages =
        [
            LdapCodec.Encode(new(1, new LdapBindRequest(3, "cn=admin,dc=x", "secret"u8.ToArray()))),
            LdapCodec.Encode(new(2, new LdapSearchRequest("dc=x", LdapScope.WholeSubtree, 10, 5, false, LdapFilter.Parse("(&(a=b)(|(c=*d*e)(!(f>=g)))(h:dn:1.2:=i))"), ["cn", "+"]), [LdapControl.PagedResults(5, [1])])),
            LdapCodec.Encode(new(3, new LdapSearchEntry(new LdapEntry("cn=x", [new("cn", "x", "y")])))),
            LdapCodec.Encode(new(4, new LdapExtendedResponse(LdapResult.Success, "1.2", new byte[] { 1 })))
        ];
        for (var i = 0; i < 40_000; i++)
        {
            var damaged = (byte[])messages[i % messages.Length].Clone();
            for (var changes = random.Next(1, 4); changes > 0; changes--)
            {
                damaged[random.Next(damaged.Length)] = (byte)random.Next(256);
            }

            try
            {
                LdapCodec.Decode(damaged.AsMemory(0, random.Next(4) == 0 ? random.Next(damaged.Length) : damaged.Length));
            }
            catch (LdapException ex)
            {
                Assert.Equal(LdapResultCode.ProtocolError, ex.ResultCode);
            }
        }
    }

    [Fact]
    public void A_filter_with_too_many_levels_is_refused()
    {
        LdapFilter filter = new LdapPresentFilter("a");
        for (var i = 0; i < 60; i++)
        {
            filter = new LdapNotFilter(filter);
        }

        var bytes = LdapCodec.Encode(new(1, new LdapSearchRequest("", LdapScope.BaseObject, 0, 0, false, filter, [])));

        Assert.Throws<LdapException>(() => LdapCodec.Decode(bytes));
    }

    private static T Travel<T>(T operation)
        where T : LdapOperation
    {
        var message = LdapCodec.Decode(LdapCodec.Encode(new(42, operation)));
        Assert.Equal(42, message.Id);
        return Assert.IsType<T>(message.Operation);
    }
}
