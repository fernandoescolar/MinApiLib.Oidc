// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class RemoveClientSecretTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_secret_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, created) = await ClientTestData.CreateClientAsync(admin);
        var fingerprint = created.GetProperty("secrets")[0].GetProperty("id").GetString();

        var response = await admin.Delete($"/api/admin/clients/{clientId}/secrets/{fingerprint}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await admin.GetJson($"/api/admin/clients/{clientId}")).GetProperty("secrets").EnumerateArray());
    }

    [Fact]
    public async Task Returns_404_when_the_client_has_no_such_secret()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin);

        var response = await admin.Delete($"/api/admin/clients/{clientId}/secrets/0123456789abcdef");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single((await admin.GetJson($"/api/admin/clients/{clientId}")).GetProperty("secrets").EnumerateArray());
    }

    [Fact]
    public async Task Returns_404_when_the_client_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/clients/missing/secrets/0123456789abcdef");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
