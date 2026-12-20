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
    }
}
