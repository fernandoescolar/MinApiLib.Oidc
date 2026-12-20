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
    public async Task A_symmetric_key_authenticates_with_client_secret_jwt_and_is_stored_encrypted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("machine");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/clients", new { clientId, allowedGrantTypes = new[] { "client_credentials" }, allowedScopes = new[] { "orders.read" } })).StatusCode);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { type = "SymmetricKey" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.Equal("SymmetricKey", body.GetProperty("secret").GetProperty("type").GetString());
        var key = body.GetProperty("value").GetString()!;
        var client = await fixture.Factory.Services.CreateScope().ServiceProvider.GetRequiredService<IClientStore>().FindClientByIdAsync(clientId);
        Assert.DoesNotContain(client!.ClientSecrets, s => s.Value.Contains(key, StringComparison.Ordinal));

        using var machine = fixture.Factory.CreateClient();
        var discovery = await machine.GetJson("/.well-known/openid-configuration");
        Assert.Contains("client_secret_jwt", discovery.GetProperty("token_endpoint_auth_methods_supported").EnumerateArray().Select(m => m.GetString()));
        var token = await machine.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["scope"] = "orders.read",
            ["client_assertion_type"] = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
            ["client_assertion"] = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = clientId,
                Audience = discovery.GetProperty("token_endpoint").GetString(),
                Expires = DateTime.UtcNow.AddMinutes(1),
                Claims = new Dictionary<string, object> { ["sub"] = clientId, ["jti"] = Guid.NewGuid().ToString() },
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha512)
            })
        });
        Assert.True(token.IsSuccessStatusCode, await token.Text());
    }

    [Theory]
    [InlineData("SymmetricKey", "too-short", "A symmetric key has at least 32 bytes.")]
    [InlineData("Other", null, "The type is SharedSecret or SymmetricKey.")]
    public async Task Returns_400_when_the_secret_is_not_valid(string type, string? value, string message)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { type, value });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_404_when_the_client_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/clients/missing/secrets", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
