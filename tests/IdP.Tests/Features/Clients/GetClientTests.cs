// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class GetClientTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_client_and_its_secrets_by_fingerprint()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, created) = await ClientTestData.CreateClientAsync(admin, "Readable");

        var response = await admin.Get($"/api/admin/clients/{clientId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var client = await response.Json();
        Assert.Equal("Readable", client.GetProperty("clientName").GetString());
        Assert.Equal(ClientTestData.RedirectUri, Assert.Single(client.GetProperty("redirectUris").EnumerateArray()).GetString());
        Assert.Equal(created.GetProperty("secrets")[0].GetProperty("id").GetString(), Assert.Single(client.GetProperty("secrets").EnumerateArray()).GetProperty("id").GetString());
        Assert.False(client.TryGetProperty("clientSecret", out _));
        Assert.False(client.TryGetProperty("clientSecrets", out _));
    }

    [Fact]
    public async Task Returns_404_when_the_client_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get("/api/admin/clients/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
