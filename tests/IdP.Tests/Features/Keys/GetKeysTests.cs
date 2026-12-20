// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Keys;

public sealed class GetKeysTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_jwks_uri_and_the_signing_keys()
    {
        using var admin = await Browser.AdminAsync(fixture);
        // Signing a token makes sure the key management created a key.
        using var anonymous = fixture.Factory.CreateClient();
        await anonymous.Get("/.well-known/openid-configuration/jwks");

        var response = await admin.Get("/api/admin/keys");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.Equal("http://localhost/.well-known/openid-configuration/jwks", body.GetProperty("jwksUri").GetString());
        var keys = body.GetProperty("keys").EnumerateArray().ToList();
        Assert.NotEmpty(keys);
        Assert.All(keys, k => Assert.False(string.IsNullOrEmpty(k.GetProperty("algorithm").GetString())));
        var created = keys.Select(k => k.GetProperty("created").GetDateTime()).ToList();
        Assert.Equal(created.OrderDescending(), created);
        Assert.Equal(["RS256"], body.GetProperty("signingAlgorithms").EnumerateArray().Select(a => a.GetString()));
        Assert.Equal(MLDsa.IsSupported, body.GetProperty("supportedAlgorithms").EnumerateArray().Any(a => a.GetString() == "ML-DSA-65"));
    }

    [Fact]
    public async Task The_schedule_follows_the_settings()
    {
        await using var host = new KeysHost(fixture, ("IdP:SigningKeys:RotationDays", "30"), ("IdP:SigningKeys:PropagationDays", "5"), ("IdP:SigningKeys:RetentionDays", "3"));
        using var admin = await host.AdminAsync();

        var key = await KeysHost.KeyAsync(admin, await host.SignerAsync());

        Assert.Equal("signing", key.GetProperty("state").GetString());
        var created = key.GetProperty("created").GetDateTime();
        Assert.Equal(DateTimeKind.Utc, created.Kind);
        Assert.Equal(created.AddDays(30), key.GetProperty("signingUntil").GetDateTime());
        Assert.Equal(created.AddDays(33), key.GetProperty("publishedUntil").GetDateTime());
        host.Clock.Ahead = TimeSpan.FromDays(25);
        Assert.Equal(2, (await host.PublishedAsync()).Count);
    }

    [Fact]
    public async Task The_server_does_not_start_when_a_key_rotates_before_it_can_sign()
    {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("IdP:Storage:Provider", "InMemory").UseSetting("IdP:SigningKeys:RotationDays", "10"));

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("RotationInterval", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_server_signs_with_ML_DSA_for_the_API_that_asks_for_it()
    {
        Assert.SkipUnless(MLDsa.IsSupported, "The cryptographic library has no ML-DSA.");
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("IdP:Storage:Provider", "InMemory")
            .UseSetting("IdP:SigningAlgorithms:0", "RS256")
            .UseSetting("IdP:SigningAlgorithms:1", "ML-DSA-65")
            .UseSetting("IdP:Seed:ApiResources:0:Name", "orders")
            .UseSetting("IdP:Seed:ApiResources:0:Scopes:0", "orders.read")
            .UseSetting("IdP:Seed:ApiResources:0:AllowedAccessTokenSigningAlgorithms:0", "ML-DSA-65")
            .UseSetting("IdP:Seed:Clients:0:ClientId", "machine")
            .UseSetting("IdP:Seed:Clients:0:ClientSecrets:0:Value", "secret".Sha256())
            .UseSetting("IdP:Seed:Clients:0:AllowedGrantTypes:0", "client_credentials")
            .UseSetting("IdP:Seed:Clients:0:AllowedScopes:0", "orders.read"));
        using var machine = factory.CreateClient();

        var response = await machine.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials", ["client_id"] = "machine", ["client_secret"] = "secret", ["scope"] = "orders.read"
        });

        Assert.True(response.IsSuccessStatusCode, await response.Text());
        var token = (await response.Json()).GetProperty("access_token").GetString();
        var keys = new JsonWebKeySet(await (await machine.Get("/.well-known/openid-configuration/jwks")).Text()).GetSigningKeys();
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters { ValidIssuer = "http://localhost", ValidAudience = "orders", ValidAlgorithms = ["ML-DSA-65"], IssuerSigningKeys = keys });
        Assert.True(result.IsValid, result.Exception?.Message);
    }

    [Fact]
    public async Task The_server_does_not_start_with_an_algorithm_it_does_not_have()
    {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("IdP:Storage:Provider", "InMemory").UseSetting("IdP:SigningAlgorithms:0", "HS256"));

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("SigningAlgorithms", error.ToString(), StringComparison.Ordinal);
    }
}
