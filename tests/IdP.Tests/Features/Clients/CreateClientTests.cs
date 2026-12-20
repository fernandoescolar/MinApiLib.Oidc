// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class CreateClientTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_the_client_its_initial_secret_and_its_location()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("app");

        var response = await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            clientName = "An application",
            allowedGrantTypes = new[] { "authorization_code" },
            redirectUris = new[] { ClientTestData.RedirectUri },
            allowedScopes = new[] { "openid", "profile" }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"http://localhost/api/admin/clients/{clientId}", response.Headers.Location?.ToString());
        var client = await response.Json();
        Assert.Equal(clientId, client.GetProperty("clientId").GetString());
        Assert.False(string.IsNullOrEmpty(client.GetProperty("clientSecret").GetString()));
        Assert.Equal("Initial secret", Assert.Single(client.GetProperty("secrets").EnumerateArray()).GetProperty("description").GetString());
        Assert.False(client.TryGetProperty("clientSecrets", out _));
    }

    [Fact]
    public async Task Gives_no_secret_to_a_public_client()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("spa");

        var response = await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            allowedGrantTypes = new[] { "authorization_code" },
            requireClientSecret = false,
            redirectUris = new[] { ClientTestData.RedirectUri },
            allowedScopes = new[] { "openid" }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var client = await response.Json();
        Assert.Equal(JsonValueKind.Null, client.GetProperty("clientSecret").ValueKind);
        Assert.Empty(client.GetProperty("secrets").EnumerateArray());
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"clientId":"   "}""")]
    [InlineData("""{"clientId":"x","enabled":"yes"}""")]
    public async Task Returns_400_when_the_body_is_not_a_client_with_an_id(string json)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostRawJson("/api/admin/clients", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_grant_types_cannot_be_combined()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/clients", new { clientId = TestData.NewName("app"), allowedGrantTypes = new[] { "implicit", "authorization_code" } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_configuration_is_not_valid()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("app");

        var response = await admin.PostJson("/api/admin/clients", new { clientId, allowedGrantTypes = new[] { "authorization_code" } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Get($"/api/admin/clients/{clientId}")).StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_id_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin, "Original");

        var response = await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            clientName = "Copy",
            allowedGrantTypes = new[] { "client_credentials" },
            allowedScopes = new[] { "orders.read" }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("clientId", out _));
        Assert.Equal("Original", (await admin.GetJson($"/api/admin/clients/{clientId}")).GetProperty("clientName").GetString());
    }
}
