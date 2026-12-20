// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.LdapAccounts;

public sealed class DeleteLdapAccountTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_account_stops_working_at_once()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (name, dn, password) = await LdapTestData.CreateAccountAsync(admin);
        await using var open = await LdapTestData.BindAsync(fixture, dn, password);
        Assert.NotEmpty(await LdapTestData.ListAsync(open, "(uid=admin)"));

        var response = await admin.Delete("/api/admin/ldap/accounts/" + name);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(LdapResultCode.InvalidCredentials, await LdapTestData.TryBindAsync(fixture, dn, password));
        // The connection it had open does not work either.
        var error = await Assert.ThrowsAsync<LdapException>(() => LdapTestData.ListAsync(open, "(uid=admin)"));
        Assert.Equal(LdapResultCode.InsufficientAccessRights, error.ResultCode);
    }

    [Fact]
    public async Task Returns_404_when_the_account_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Delete("/api/admin/ldap/accounts/missing")).StatusCode);
    }
}
