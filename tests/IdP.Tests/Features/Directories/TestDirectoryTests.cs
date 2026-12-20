// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class TestDirectoryTests(IdPFixture fixture, OpenLdapFixture ldap)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Shows_the_account_a_user_would_have_without_creating_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var group = await CreateGroupAsync(admin);
        var alias = await data.CreateAsync(["user02"], b => b["groups"] = new[] { new { dn = "cn=admins,ou=groups," + OpenLdapFixture.BaseDn, groupId = group.Id } });

        var result = await TestAsync(admin, alias, "user02");

        Assert.Equal(JsonValueKind.Null, result.GetProperty("error").ValueKind);
        var user = result.GetProperty("user");
        Assert.Equal((OpenLdapFixture.UserDn("user02"), "user02@example.org", "Number 2"), (user.GetProperty("dn").GetString(), user.GetProperty("email").GetString(), user.GetProperty("lastName").GetString()));
        Assert.Equal("Tester", user.GetProperty("attributes").GetProperty("job").GetString());
        Assert.Equal([group.Name], user.GetProperty("groups").EnumerateArray().Select(g => g.GetString()));
        Assert.False(await fixture.Db.Users.AnyAsync(u => u.UserName == "user02", Ct));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("startTls")]
    [InlineData("ldaps")]
    public async Task Connects_with_each_security(string security)
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["user02"], b =>
        {
            b["security"] = security;
            b["port"] = security == "ldaps" ? ldap.TlsPort : ldap.Port;
            b["trustedCertificates"] = ldap.Certificate.ExportCertificatePem();
        });

        Assert.Equal(JsonValueKind.Null, (await TestAsync(admin, alias, null)).GetProperty("error").ValueKind);
    }

    [Fact]
    public async Task Says_what_is_wrong()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var none = await data.CreateAsync(["nobody"]);
        Assert.Contains("found no users", (await TestAsync(admin, none, null)).GetProperty("error").GetString(), StringComparison.Ordinal);
        Assert.Contains("no user with that name", (await TestAsync(admin, none, "user02")).GetProperty("error").GetString(), StringComparison.Ordinal);

        var password = await data.CreateAsync(["nobody"], b => { b["bindPassword"] = "wrong"; b["enabled"] = false; });
        Assert.Contains("InvalidCredentials", (await TestAsync(admin, password, null)).GetProperty("error").GetString(), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostJson("/api/admin/directories/missing/actions/test", new { })).StatusCode);
    }

    private static async Task<JsonElement> TestAsync(HttpClient admin, string alias, string? userName)
    {
        var response = await admin.PostJson($"/api/admin/directories/{alias}/actions/test", new { userName });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Json();
    }

    private static async Task<(string Id, string Name)> CreateGroupAsync(HttpClient admin)
    {
        var name = TestData.NewName("group");
        var response = await admin.PostJson("/api/admin/groups", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((await response.Json()).GetProperty("id").GetString()!, name);
    }
}
