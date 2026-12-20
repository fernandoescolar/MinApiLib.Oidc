// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.LdapAccounts;

public sealed class CreateLdapAccountTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_the_password_that_binds()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("wiki").ToLowerInvariant();

        var response = await admin.PostJson("/api/admin/ldap/accounts", new { name, expiresAt = DateTime.UtcNow.AddDays(30) });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/admin/ldap/accounts/" + name, response.Headers.Location?.ToString());
        var body = await response.Json();
        var account = body.GetProperty("account");
        Assert.Equal($"cn={name},ou=services,{LdapTestData.BaseDn}", account.GetProperty("dn").GetString());
        Assert.Equal(IdPFixture.AdminUserName, account.GetProperty("createdBy").GetString());
        Assert.Equal(LdapResultCode.Success, await LdapTestData.TryBindAsync(fixture, account.GetProperty("dn").GetString()!, body.GetProperty("password").GetString()!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("With Spaces")]
    [InlineData("a,ou=users")]
    [InlineData("-a")]
    public async Task Returns_400_when_the_name_is_not_valid(string? name)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/ldap/accounts", new { name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_taken_or_the_expiration_is_past()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (name, dn, password) = await LdapTestData.CreateAccountAsync(admin);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostJson("/api/admin/ldap/accounts", new { name })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostJson("/api/admin/ldap/accounts", new { name = "old", expiresAt = DateTime.UtcNow.AddDays(-1) })).StatusCode);
        Assert.Equal(LdapResultCode.Success, await LdapTestData.TryBindAsync(fixture, dn, password));
    }
}
