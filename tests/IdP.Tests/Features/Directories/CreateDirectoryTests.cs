// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Directories;

public sealed class CreateDirectoryTests(IdPFixture fixture, OpenLdapFixture ldap)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Stores_the_password_encrypted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["nobody"]);

        var stored = await fixture.Db.Directories.FindAsync(d => d.Alias == alias, Ct);

        Assert.NotNull(stored!.BindPassword);
        Assert.DoesNotContain(OpenLdapFixture.AdminPassword, stored.BindPassword, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("alias", "with space")]
    [InlineData("alias", "local")]
    [InlineData("displayName", "")]
    [InlineData("host", "ldap://server")]
    [InlineData("port", 70000)]
    [InlineData("trustedCertificates", "not a certificate")]
    [InlineData("bindDn", "admin")]
    [InlineData("bindPassword", "")]
    [InlineData("baseDn", "")]
    [InlineData("userFilter", "uid=x")]
    [InlineData("idAttribute", "")]
    [InlineData("emailAttribute", "mail)(x=*")]
    [InlineData("syncIntervalMinutes", -1)]
    public async Task Refuses_what_is_wrong(string field, object value)
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var body = data.Body(TestData.NewName("dir"), "nobody");
        body[field] = value;

        var response = await admin.PostJson("/api/admin/directories", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty(field, out _), await response.Text());
    }

    [Fact]
    public async Task Refuses_groups_that_do_not_exist_claims_it_cannot_give_and_taken_aliases()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var data = new DirectoryTestData(admin, ldap);
        var alias = await data.CreateAsync(["nobody"]);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostJson("/api/admin/directories", data.Body(alias, "nobody"))).StatusCode);

        var groups = data.Body(TestData.NewName("dir"), "nobody");
        groups["groups"] = new[] { new { dn = "cn=admins," + OpenLdapFixture.BaseDn, groupId = "missing" } };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostJson("/api/admin/directories", groups)).StatusCode);

        var claims = data.Body(TestData.NewName("dir"), "nobody");
        claims["attributes"] = new Dictionary<string, string> { ["role"] = "title" };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostJson("/api/admin/directories", claims)).StatusCode);
    }
}
