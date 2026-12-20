// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class AddClientSecretTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_a_generated_secret_that_authenticates_the_client()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("machine");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/clients", new { clientId, allowedGrantTypes = new[] { "client_credentials" }, allowedScopes = new[] { "orders.read" } })).StatusCode);
        var expiration = DateTime.UtcNow.AddDays(10);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { description = "Rotation", expiration });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.Equal("Rotation", body.GetProperty("secret").GetProperty("description").GetString());
        Assert.Equal(2, (await admin.GetJson($"/api/admin/clients/{clientId}")).GetProperty("secrets").GetArrayLength());
        using var machine = fixture.Factory.CreateClient();
        var token = await machine.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_secret"] = body.GetProperty("value").GetString()!,
            ["scope"] = "orders.read"
        });
        Assert.Equal(HttpStatusCode.OK, token.StatusCode);
    }

    [Fact]
    public async Task Keeps_the_value_the_caller_chose()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { value = "chosen-secret" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("chosen-secret", (await response.Json()).GetProperty("value").GetString());
    }

    [Fact]
    public async Task Returns_404_when_the_client_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/clients/missing/secrets", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
