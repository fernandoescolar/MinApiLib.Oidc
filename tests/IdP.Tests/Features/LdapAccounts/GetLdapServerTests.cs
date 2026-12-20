// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.LdapAccounts;

public sealed class GetLdapServerTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_settings_and_the_accounts()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (name, dn, password) = await LdapTestData.CreateAccountAsync(admin);
        Assert.Equal(LdapResultCode.Success, await LdapTestData.TryBindAsync(fixture, dn, password));

        var response = await admin.Get("/api/admin/ldap");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("hash", await response.Text(), StringComparison.OrdinalIgnoreCase);
        var server = await response.Json();
        Assert.True(server.GetProperty("enabled").GetBoolean());
        Assert.True(server.GetProperty("startTls").GetBoolean());
        Assert.False(server.GetProperty("passwordsInClear").GetBoolean());
        Assert.True(server.GetProperty("usersCanBind").GetBoolean());
        Assert.Equal(LdapTestData.BaseDn, server.GetProperty("baseDn").GetString());
        var account = server.GetProperty("accounts").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name);
        Assert.Equal(JsonValueKind.String, account.GetProperty("lastUsedAt").ValueKind);
    }

    [Fact]
    public async Task Returns_401_without_a_session()
    {
        using var browser = fixture.CreateBrowser();

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.Get("/api/admin/ldap")).StatusCode);
    }
}
