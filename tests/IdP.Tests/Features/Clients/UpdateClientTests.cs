// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class UpdateClientTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_client_keeping_its_id_and_secrets()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, created) = await ClientTestData.CreateClientAsync(admin, "Before");

        var response = await admin.PutJson($"/api/admin/clients/{clientId}", new
        {
            clientId = "renamed",
            clientName = "After",
            allowedGrantTypes = new[] { "authorization_code" },
            redirectUris = new[] { "https://other.example.com/cb" },
            allowedScopes = new[] { "openid" }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var client = await response.Json();
        Assert.Equal(clientId, client.GetProperty("clientId").GetString());
        Assert.Equal("After", client.GetProperty("clientName").GetString());
        Assert.Equal(created.GetProperty("secrets")[0].GetProperty("id").GetString(), Assert.Single(client.GetProperty("secrets").EnumerateArray()).GetProperty("id").GetString());
        Assert.Equal("https://other.example.com/cb", Assert.Single((await admin.GetJson($"/api/admin/clients/{clientId}")).GetProperty("redirectUris").EnumerateArray()).GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Get("/api/admin/clients/renamed")).StatusCode);
    }

    [Fact]
    public async Task Returns_404_when_the_client_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutJson("/api/admin/clients/missing", new { clientId = "missing", allowedGrantTypes = new[] { "client_credentials" } });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"clientId":"x","allowedGrantTypes":["implicit","authorization_code"]}""")]
    public async Task Returns_400_when_the_body_is_not_a_valid_client(string json)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin, "Unchanged");

        var response = await admin.PutRawJson($"/api/admin/clients/{clientId}", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Unchanged", (await admin.GetJson($"/api/admin/clients/{clientId}")).GetProperty("clientName").GetString());
    }

    [Fact]
    public async Task Returns_400_when_the_configuration_is_not_valid()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin, "Unchanged");

        var response = await admin.PutJson($"/api/admin/clients/{clientId}", new { clientId, clientName = "Changed", allowedGrantTypes = new[] { "authorization_code" } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Unchanged", (await admin.GetJson($"/api/admin/clients/{clientId}")).GetProperty("clientName").GetString());
    }
}
