// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Tests;

public class LdapFilterTests
{
    [Theory]
    [InlineData("(uid=alice)")]
    [InlineData("(objectClass=*)")]
    [InlineData("(&(objectClass=person)(|(uid=a)(mail=a@b.c))(!(disabled=TRUE)))")]
    [InlineData("(cn=a*b*c)")]
    [InlineData("(cn=*b*)")]
    [InlineData("(cn=a*)")]
    [InlineData("(cn=*c)")]
    [InlineData("(age>=18)")]
    [InlineData("(age<=18)")]
    [InlineData("(cn~=alice)")]
    [InlineData("(cn=Álvaro \\28x\\29 \\2a \\5c)")]
    [InlineData("(guid=\\ff\\00a)")]
    [InlineData("(memberOf:1.2.840.113556.1.4.1941:=cn=g,dc=x)")]
    [InlineData("(ou:dn:=people)")]
    [InlineData("(:dn:2.4.6.8.10:=x)")]
    [InlineData("(&)")]
    [InlineData("(|)")]
    [InlineData("(cn=)")]
    public void Reads_and_writes_the_same_text_and_travels(string text)
    {
        var filter = LdapFilter.Parse(text);
        Assert.Equal(text, filter.ToString());

        var sent = new LdapMessage(1, new LdapSearchRequest("", LdapScope.WholeSubtree, 0, 0, false, filter, []));
        var received = Assert.IsType<LdapSearchRequest>(LdapCodec.Decode(LdapCodec.Encode(sent)).Operation);
        Assert.Equal(text, received.Filter.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("uid=alice")]
    [InlineData("(uid=alice")]
    [InlineData("(uid=alice))")]
    [InlineData("(uid)")]
    [InlineData("(=x)")]
    [InlineData("(u id=x)")]
    [InlineData("(a>>=x)")]
    [InlineData("(cn=\\4)")]
    [InlineData("(cn=\\zz)")]
    [InlineData("(!(a=b)(c=d))")]
    [InlineData("(:=x)")]
    public void Rejects_what_is_not_a_filter(string text) => Assert.Throws<FormatException>(() => LdapFilter.Parse(text));

    [Fact]
    public void Rejects_filters_without_end()
        => Assert.Throws<FormatException>(() => LdapFilter.Parse(string.Concat(Enumerable.Repeat("(!", 10_000)) + "(a=b)" + new string(')', 10_000)));

    [Fact]
    public void A_value_cannot_change_the_filter()
    {
        const string Attack = "*)(uid=*))(|(uid=*";

        Assert.Equal("(uid=\\2a\\29\\28uid=\\2a\\29\\29\\28|\\28uid=\\2a)", new LdapEqualFilter("uid", Attack).ToString());
        var parsed = Assert.IsType<LdapEqualFilter>(LdapFilter.Parse($"(uid={LdapFilter.Escape(Attack)})"));
        Assert.Equal(Attack, Encoding.UTF8.GetString(parsed.Value.Span));
    }
}
