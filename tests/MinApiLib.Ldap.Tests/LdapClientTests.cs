// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Tests;

public class LdapClientTests(OpenLdapFixture ldap)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(LdapSecurity.None)]
    [InlineData(LdapSecurity.StartTls)]
    [InlineData(LdapSecurity.Ldaps)]
    public async Task Binds_and_searches(LdapSecurity security)
    {
        await using var client = await ConnectAsync(security);
        await client.BindAsync(OpenLdapFixture.AdminDn, OpenLdapFixture.AdminPassword, Ct);

        var entry = Assert.Single(await ListAsync(client, new LdapSearch(OpenLdapFixture.BaseDn, new LdapEqualFilter("uid", "user01")) { Attributes = ["mail", "entryUUID", "memberOf"] }));

        Assert.Equal(OpenLdapFixture.UserDn("user01"), entry.Dn);
        Assert.Equal("user01@example.org", entry.Text("MAIL"));
        Assert.True(Guid.TryParse(entry.Text("entryUUID"), out _));
        Assert.Equal(2, entry.Texts("memberOf").Count());
        Assert.Null(entry.Text("sn"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(500)]
    public async Task Reads_every_page(int pageSize)
    {
        await using var client = await AdminAsync();

        var entries = await ListAsync(client, new LdapSearch("ou=people," + OpenLdapFixture.BaseDn, LdapFilter.Parse("(&(objectClass=inetOrgPerson)(uid=user*))")) { PageSize = pageSize, Attributes = ["uid"] });

        Assert.Equal(OpenLdapFixture.Users, entries.Select(e => e.Text("uid")).Distinct().Count());
    }

    [Fact]
    public async Task Stops_at_the_limit_and_the_connection_goes_on()
    {
        await using var client = await AdminAsync();

        Assert.Equal(2, (await ListAsync(client, new LdapSearch(OpenLdapFixture.BaseDn, LdapFilter.Any) { SizeLimit = 2 })).Count);
        await foreach (var _ in client.SearchAsync(new LdapSearch(OpenLdapFixture.BaseDn, LdapFilter.Any), Ct))
        {
            break;
        }

        Assert.Single(await ListAsync(client, new LdapSearch(OpenLdapFixture.BaseDn, new LdapEqualFilter("uid", "user05"))));
    }

    [Fact]
    public async Task Finds_values_with_special_characters()
    {
        await using var client = await AdminAsync();

        Assert.Single(await ListAsync(client, new LdapSearch(OpenLdapFixture.BaseDn, new LdapEqualFilter("cn", "Álvaro (Ñ) *"))));
        Assert.Single(await ListAsync(client, new LdapSearch(OpenLdapFixture.BaseDn, LdapFilter.Parse("(cn=álv*\\28*)"))));
        Assert.Empty(await ListAsync(client, new LdapSearch(OpenLdapFixture.BaseDn, new LdapEqualFilter("uid", "*"))));
    }

    [Fact]
    public async Task Says_when_the_password_is_wrong_and_can_try_again()
    {
        await using var client = await ConnectAsync(LdapSecurity.None);

        var error = await Assert.ThrowsAsync<LdapException>(() => client.BindAsync(OpenLdapFixture.UserDn("user01"), "wrong", Ct));
        Assert.Equal(LdapResultCode.InvalidCredentials, error.ResultCode);

        await client.BindAsync(OpenLdapFixture.UserDn("user01"), "Secret-user01", Ct);
    }

    [Fact]
    public async Task An_empty_password_is_never_sent()
    {
        await using var client = await ConnectAsync(LdapSecurity.None);

        await Assert.ThrowsAsync<ArgumentException>(() => client.BindAsync(OpenLdapFixture.UserDn("user01"), "", Ct));
    }

    [Fact]
    public async Task A_base_that_does_not_exist_is_an_error()
    {
        await using var client = await AdminAsync();

        var error = await Assert.ThrowsAsync<LdapException>(() => ListAsync(client, new LdapSearch("ou=missing," + OpenLdapFixture.BaseDn, LdapFilter.Any)));

        Assert.Equal(LdapResultCode.NoSuchObject, error.ResultCode);
    }

    [Theory]
    [InlineData(LdapSecurity.StartTls)]
    [InlineData(LdapSecurity.Ldaps)]
    public async Task Refuses_a_certificate_it_does_not_trust(LdapSecurity security)
    {
        var options = new LdapClientOptions { Host = ldap.Host, Port = security == LdapSecurity.Ldaps ? ldap.TlsPort : ldap.Port, Security = security };

        var error = await Assert.ThrowsAsync<LdapException>(() => LdapClient.ConnectAsync(options, Ct));

        Assert.Equal(LdapResultCode.ServerDown, error.ResultCode);
    }

    [Fact]
    public async Task Refuses_a_certificate_of_another_name()
    {
        var options = new LdapClientOptions { Host = "127.0.0.1", Port = ldap.TlsPort, TrustedCertificates = [ldap.Certificate] };

        var error = await Assert.ThrowsAsync<LdapException>(() => LdapClient.ConnectAsync(options, Ct));

        Assert.Equal(LdapResultCode.ServerDown, error.ResultCode);
    }

    [Fact]
    public async Task Data_in_clear_after_StartTLS_is_refused()
    {
        // Somebody in between adds an answer of their own to the one of the server.
        var answer = LdapCodec.Encode(new(1, new LdapExtendedResponse(LdapResult.Success)));
        var injected = LdapCodec.Encode(new(2, new LdapBindResponse(LdapResult.Success)));
        using var server = new FakeServer(stream => stream.WriteAsync(new ReadOnlyMemory<byte>([.. answer, .. injected]), Ct).AsTask());

        var error = await Assert.ThrowsAsync<LdapException>(() => LdapClient.ConnectAsync(new() { Host = "127.0.0.1", Port = server.Port, Security = LdapSecurity.StartTls }, Ct));

        Assert.Equal(LdapResultCode.ProtocolError, error.ResultCode);
    }

    [Fact]
    public async Task A_server_that_does_not_answer_times_out_and_one_that_leaves_is_down()
    {
        using var silent = new FakeServer(_ => Task.Delay(Timeout.Infinite, Ct));
        await using var waiting = await LdapClient.ConnectAsync(new() { Host = "127.0.0.1", Port = silent.Port, Security = LdapSecurity.None, Timeout = TimeSpan.FromMilliseconds(200) }, Ct);
        Assert.Equal(LdapResultCode.Timeout, (await Assert.ThrowsAsync<LdapException>(() => waiting.BindAsync("cn=x", "x", Ct))).ResultCode);

        using var leaving = new FakeServer(_ => Task.CompletedTask);
        await using var left = await LdapClient.ConnectAsync(new() { Host = "127.0.0.1", Port = leaving.Port, Security = LdapSecurity.None }, Ct);
        Assert.Equal(LdapResultCode.ServerDown, (await Assert.ThrowsAsync<LdapException>(() => left.BindAsync("cn=x", "x", Ct))).ResultCode);
    }

    private async Task<LdapClient> AdminAsync()
    {
        var client = await ConnectAsync(LdapSecurity.None);
        await client.BindAsync(OpenLdapFixture.AdminDn, OpenLdapFixture.AdminPassword, Ct);
        return client;
    }

    private Task<LdapClient> ConnectAsync(LdapSecurity security)
        => LdapClient.ConnectAsync(new()
        {
            Host = ldap.Host,
            Port = security == LdapSecurity.Ldaps ? ldap.TlsPort : ldap.Port,
            Security = security,
            TrustedCertificates = [ldap.Certificate]
        }, Ct);

    private static async Task<List<LdapEntry>> ListAsync(LdapClient client, LdapSearch search)
    {
        var entries = new List<LdapEntry>();
        await foreach (var entry in client.SearchAsync(search, Ct))
        {
            entries.Add(entry);
        }

        return entries;
    }
}
