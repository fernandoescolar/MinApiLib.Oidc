// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

public class LdapServerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(LdapSecurity.StartTls)]
    [InlineData(LdapSecurity.Ldaps)]
    public async Task Binds_and_finds_a_user(LdapSecurity security)
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.ConnectAsync(security);
        await client.BindAsync(TestServer.AppDn, TestServer.Password, Ct);

        var user = Assert.Single(await TestServer.ListAsync(client, "(&(objectClass=inetOrgPerson)(uid=USER01))"));

        Assert.Equal("uid=user01,ou=users," + TestServer.BaseDn, user.Dn);
        Assert.Equal(["objectClass", "uid", "cn", "sn", "mail"], user.Attributes.Select(a => a.Name));
        Assert.Equal(1, server.Directory.Read);
    }

    [Fact]
    public async Task Returns_the_attributes_that_are_asked_for()
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.BindAsync();

        async Task<string> NamesAsync(params string[] attributes)
            => string.Join(' ', Assert.Single(await TestServer.ListAsync(client, "(uid=user01)", attributes: attributes)).Attributes.Select(a => a.Name));

        Assert.Equal("mail", await NamesAsync("MAIL", "missing"));
        Assert.Equal("", await NamesAsync("1.1"));
        Assert.Equal("cn memberOf", await NamesAsync("memberof", "cn"));
        Assert.Equal("entryUUID createTimestamp memberOf entryDN subschemaSubentry", await NamesAsync("+"));
        Assert.Equal("objectClass uid cn sn mail entryUUID", await NamesAsync("*", "entryUUID"));
    }

    [Fact]
    public async Task Each_scope_has_its_entries()
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.BindAsync();

        async Task<int> CountAsync(string baseDn, LdapScope scope) => (await TestServer.ListAsync(client, "(objectClass=*)", baseDn, scope)).Count;

        Assert.Equal(1, await CountAsync(TestServer.BaseDn, LdapScope.BaseObject));
        Assert.Equal(2, await CountAsync(TestServer.BaseDn, LdapScope.SingleLevel));
        Assert.Equal(1 + 2 + 26 + 2, await CountAsync(TestServer.BaseDn, LdapScope.WholeSubtree));
        Assert.Equal(1, await CountAsync("ou=users," + TestServer.BaseDn, LdapScope.BaseObject));
        Assert.Equal(26, await CountAsync("OU=Users, DC=example,dc=com", LdapScope.SingleLevel));
        Assert.Equal(3, await CountAsync("ou=groups," + TestServer.BaseDn, LdapScope.WholeSubtree));
        Assert.Equal(1, await CountAsync("uid=Doe\\, John,ou=users," + TestServer.BaseDn, LdapScope.BaseObject));
        Assert.Equal(0, await CountAsync("uid=user01,ou=users," + TestServer.BaseDn, LdapScope.SingleLevel));
        Assert.Empty(await TestServer.ListAsync(client, "(mail=other)", "uid=user01,ou=users," + TestServer.BaseDn, LdapScope.BaseObject));
        foreach (var missing in new[] { "uid=missing,ou=users," + TestServer.BaseDn, "cn=user01,ou=users," + TestServer.BaseDn, "ou=other," + TestServer.BaseDn, "dc=other" })
        {
            Assert.Equal(LdapResultCode.NoSuchObject, (await Assert.ThrowsAsync<LdapException>(() => CountAsync(missing, LdapScope.BaseObject))).ResultCode);
        }

        Assert.Equal(LdapResultCode.InvalidDNSyntax, (await Assert.ThrowsAsync<LdapException>(() => CountAsync("users", LdapScope.BaseObject))).ResultCode);
    }

    [Fact]
    public async Task Finds_the_groups_of_a_user_without_reading_the_users()
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.BindAsync();

        var groups = await TestServer.ListAsync(client, "(&(objectClass=groupOfNames)(member=UID=user02,ou=users,dc=example,dc=com))");

        Assert.Equal("cn=admins,ou=groups," + TestServer.BaseDn, Assert.Single(groups).Dn);
        Assert.Equal(2, server.Directory.Read);
        Assert.Equal(2, (await TestServer.ListAsync(client, "(memberOf=cn=admins,ou=groups,dc=example,dc=com)")).Count);
    }

    [Fact]
    public async Task Pages_and_limits()
    {
        await using var server = await TestServer.StartAsync(o => o.MaxPageSize = 10);
        await using var client = await server.BindAsync();

        Assert.Equal(25, (await TestServer.ListAsync(client, "(uid=user*)", pageSize: 7)).Select(e => e.Dn).Distinct().Count());
        Assert.Equal(25, (await TestServer.ListAsync(client, "(uid=user*)", pageSize: 500)).Count);
        Assert.Equal(LdapResultCode.SizeLimitExceeded, (await Assert.ThrowsAsync<LdapException>(() => TestServer.ListAsync(client, "(uid=user*)"))).ResultCode);
        Assert.Equal(10, (await TestServer.ListAsync(client, "(uid=user0*)")).Count + 1);
        Assert.Equal(12, (await TestServer.ListAsync(client, "(uid=user*)", pageSize: 5, sizeLimit: 12)).Count);
    }

    [Fact]
    public async Task A_page_only_goes_on_with_its_own_search()
    {
        await using var server = await TestServer.StartAsync(o => o.AllowPasswordsInClear = true);
        using var raw = new RawClient(server.Server.Port!.Value);
        await raw.AskAsync(new LdapBindRequest(3, TestServer.AppDn, Encoding.UTF8.GetBytes(TestServer.Password)));
        static LdapSearchRequest Search(string filter) => new(TestServer.BaseDn, LdapScope.WholeSubtree, 0, 0, false, LdapFilter.Parse(filter), []);

        var page = await raw.AskAsync(Search("(uid=user*)"), LdapControl.PagedResults(5, []));
        var cookie = page.Controls[0].ReadPagedResults().Cookie;
        Assert.NotEmpty(cookie);

        var other = await raw.AskAsync(Search("(uid=*)"), LdapControl.PagedResults(5, cookie));
        Assert.Equal(LdapResultCode.UnwillingToPerform, Assert.IsType<LdapSearchDone>(other.Operation).Result.Code);

        // Another identity does not get what is left either.
        await raw.AskAsync(new LdapBindRequest(3, "", ReadOnlyMemory<byte>.Empty));
        var later = await raw.AskAsync(Search("(uid=user*)"), LdapControl.PagedResults(5, cookie));
        Assert.Equal(LdapResultCode.UnwillingToPerform, Assert.IsType<LdapSearchDone>(later.Operation).Result.Code);
    }

    [Fact]
    public async Task Without_a_bind_there_is_only_the_description_of_the_server()
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.ConnectAsync(LdapSecurity.None);

        var root = Assert.Single(await TestServer.ListAsync(client, "(objectClass=*)", "", LdapScope.BaseObject, 0, 0, "+", "*"));
        Assert.Equal(TestServer.BaseDn, root.Text("namingContexts"));
        Assert.Contains(LdapOids.StartTls, root.Texts("supportedExtension"));
        var schema = Assert.Single(await TestServer.ListAsync(client, "(objectClass=subschema)", root.Text("subschemaSubentry")!, LdapScope.BaseObject));
        Assert.Contains(schema.Texts("objectClasses"), c => c.Contains("inetOrgPerson", StringComparison.Ordinal));

        Assert.Equal(LdapResultCode.InsufficientAccessRights, (await Assert.ThrowsAsync<LdapException>(() => TestServer.ListAsync(client, "(uid=user01)"))).ResultCode);
        Assert.Equal(0, server.Directory.Read);
    }

    [Fact]
    public async Task A_user_only_sees_itself()
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.BindAsync("uid=user01,ou=users," + TestServer.BaseDn);

        Assert.Equal("user01", Assert.Single(await TestServer.ListAsync(client, "(objectClass=*)")).Text("uid"));
        Assert.Empty(await TestServer.ListAsync(client, "(uid=user02)"));
        Assert.Empty(await TestServer.ListAsync(client, "(objectClass=*)", "uid=user02,ou=users," + TestServer.BaseDn, LdapScope.BaseObject));
        Assert.Empty(await TestServer.ListAsync(client, "(objectClass=*)", "ou=groups," + TestServer.BaseDn));
    }

    [Fact]
    public async Task Refuses_the_binds_it_should()
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.ConnectAsync();
        await client.BindAsync(TestServer.AppDn, TestServer.Password, Ct);

        async Task<LdapResultCode> BindAsync(LdapClient c, string dn, string password) => (await Assert.ThrowsAsync<LdapException>(() => c.BindAsync(dn, password, Ct))).ResultCode;

        Assert.Equal(LdapResultCode.InvalidCredentials, await BindAsync(client, TestServer.AppDn, "wrong"));
        // A failed bind leaves the connection without the identity it had.
        Assert.Equal(LdapResultCode.InsufficientAccessRights, (await Assert.ThrowsAsync<LdapException>(() => TestServer.ListAsync(client, "(uid=user01)"))).ResultCode);
        Assert.Equal(LdapResultCode.InvalidDNSyntax, await BindAsync(client, "app", TestServer.Password));
        Assert.Equal(LdapResultCode.Unavailable, await BindAsync(client, TestServer.AppDn, "fail"));

        await using var clear = await server.ConnectAsync(LdapSecurity.None);
        Assert.Equal(LdapResultCode.ConfidentialityRequired, await BindAsync(clear, TestServer.AppDn, TestServer.Password));
    }

    [Fact]
    public async Task Refuses_what_it_does_not_do()
    {
        await using var server = await TestServer.StartAsync();
        using var raw = new RawClient(server.Server.Port!.Value);

        async Task<LdapResultCode> BindAsync(LdapBindRequest bind) => Assert.IsType<LdapBindResponse>((await raw.AskAsync(bind)).Operation).Result.Code;

        Assert.Equal(LdapResultCode.UnwillingToPerform, await BindAsync(new(3, TestServer.AppDn, ReadOnlyMemory<byte>.Empty)));
        Assert.Equal(LdapResultCode.ProtocolError, await BindAsync(new(2, TestServer.AppDn, new byte[] { 1 })));
        Assert.Equal(LdapResultCode.Success, await BindAsync(new(3, "", ReadOnlyMemory<byte>.Empty)));
        // SASL: the choice [3] instead of a simple password.
        var sasl = await raw.AskBytesAsync(Convert.FromHexString("301202010160" + "0D02010304" + "00A306" + "0404" + "504C4149"));
        Assert.Equal(LdapResultCode.AuthMethodNotSupported, Assert.IsType<LdapBindResponse>(sasl.Operation).Result.Code);

        foreach (var kind in Enum.GetValues<LdapUpdateKind>())
        {
            var update = Assert.IsType<LdapUpdateResponse>((await raw.AskAsync(new LdapUpdateRequest(kind))).Operation);
            Assert.Equal((kind, LdapResultCode.UnwillingToPerform), (update.Kind, update.Result.Code));
        }

        Assert.Equal(LdapResultCode.ProtocolError, Assert.IsType<LdapExtendedResponse>((await raw.AskAsync(new LdapExtendedRequest("1.2.3"))).Operation).Result.Code);
        Assert.Equal(LdapResultCode.UnavailableCriticalExtension, Assert.IsType<LdapExtendedResponse>((await raw.AskAsync(new LdapExtendedRequest(LdapOids.WhoAmI), new LdapControl("1.2.3", true, null))).Operation).Result.Code);
        Assert.True(Assert.IsType<LdapExtendedResponse>((await raw.AskAsync(new LdapExtendedRequest(LdapOids.WhoAmI))).Operation).Value!.Value.IsEmpty);
    }

    [Fact]
    public async Task What_is_not_LDAP_ends_the_connection_with_a_notice()
    {
        await using var server = await TestServer.StartAsync();
        using var raw = new RawClient(server.Server.Port!.Value);

        var notice = await raw.AskBytesAsync("GET / HTTP/1.1\r\n\r\n"u8.ToArray());

        Assert.Equal((0, LdapOids.NoticeOfDisconnection), (notice.Id, Assert.IsType<LdapExtendedResponse>(notice.Operation).Oid));
        Assert.True(await raw.IsClosedAsync());
    }

    [Fact]
    public async Task Data_in_clear_after_StartTLS_ends_the_connection()
    {
        await using var server = await TestServer.StartAsync();
        using var raw = new RawClient(server.Server.Port!.Value);

        var answer = await raw.AskBytesAsync([.. LdapCodec.Encode(new(1, new LdapExtendedRequest(LdapOids.StartTls))), .. LdapCodec.Encode(new(2, new LdapExtendedRequest(LdapOids.WhoAmI)))]);

        Assert.Equal(0, answer.Id);
        Assert.True(await raw.IsClosedAsync());
    }

    [Fact]
    public async Task Idle_and_extra_connections_are_closed()
    {
        await using var server = await TestServer.StartAsync(o => { o.IdleTimeout = TimeSpan.FromMilliseconds(500); o.MaxConnections = 1; });
        using var first = new RawClient(server.Server.Port!.Value);
        await first.AskAsync(new LdapExtendedRequest(LdapOids.WhoAmI));
        using var second = new RawClient(server.Server.Port!.Value);

        Assert.True(await second.IsClosedAsync());
        Assert.Equal(LdapOids.NoticeOfDisconnection, Assert.IsType<LdapExtendedResponse>((await first.ReadAsync()).Operation).Oid);
        Assert.True(await first.IsClosedAsync());
    }

    [Fact]
    public async Task A_slow_search_ends_in_time_and_a_failure_is_not_told()
    {
        await using var server = await TestServer.StartAsync(o => o.SearchTimeout = TimeSpan.FromMilliseconds(200));
        await using var client = await server.BindAsync();

        server.Directory.BeforeEntry = ct => Task.Delay(Timeout.Infinite, ct);
        Assert.Equal(LdapResultCode.TimeLimitExceeded, (await Assert.ThrowsAsync<LdapException>(() => TestServer.ListAsync(client, "(uid=user01)"))).ResultCode);

        server.Directory.BeforeEntry = _ => throw new InvalidOperationException("a secret");
        var error = await Assert.ThrowsAsync<LdapException>(() => TestServer.ListAsync(client, "(uid=user01)"));
        Assert.Equal(LdapResultCode.Other, error.ResultCode);
        Assert.DoesNotContain("secret", error.Message, StringComparison.Ordinal);

        server.Directory.BeforeEntry = null;
        Assert.Single(await TestServer.ListAsync(client, "(uid=user01)"));
    }

    [Fact]
    public async Task An_open_connection_does_not_outlive_its_account()
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.BindAsync();
        Assert.Single(await TestServer.ListAsync(client, "(uid=user01)"));

        server.Directory.Revoked = true;

        Assert.Equal(LdapResultCode.InsufficientAccessRights, (await Assert.ThrowsAsync<LdapException>(() => TestServer.ListAsync(client, "(uid=user01)"))).ResultCode);
    }

    [Fact]
    public async Task Many_clients_at_once()
    {
        await using var server = await TestServer.StartAsync();

        await Task.WhenAll(Enumerable.Range(1, 50).Select(async i =>
        {
            await using var client = await server.BindAsync();
            for (var n = 0; n < 5; n++)
            {
                Assert.Equal(25, (await TestServer.ListAsync(client, "(uid=user*)", pageSize: 10)).Count);
            }
        }));
    }

    [Fact]
    public async Task Stops_once_with_clients_connected()
    {
        await using var server = await TestServer.StartAsync();
        await using var client = await server.BindAsync();
        var port = server.Server.TlsPort!.Value;

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => server.Server.StopAsync(Ct), Ct)));

        await Assert.ThrowsAsync<LdapException>(() => TestServer.ListAsync(client, "(uid=user01)"));
        using var late = new TcpClient();
        await Assert.ThrowsAsync<SocketException>(() => late.ConnectAsync("localhost", port, Ct).AsTask());
    }

    [Fact]
    public async Task Needs_a_base_and_a_certificate()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => TestServer.StartAsync(o => o.BaseDn = "example.com"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => TestServer.StartAsync(o => o.Certificate = null));
    }
}
