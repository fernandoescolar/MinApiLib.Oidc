// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>The JWT bearer grant (RFC 7523): a partner gets tokens for the users it has authenticated.</summary>
public sealed class JwtBearerGrantTests(InstallationsFixture installations)
{
    private const string Grant = "urn:ietf:params:oauth:grant-type:jwt-bearer";

    [Theory, EveryDatabase]
    public async Task The_assertion_of_a_trusted_issuer_gets_a_token_once(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync();
        var partner = await admin.CreateClientAsync([Grant]);
        var issuer = "https://" + AdminApi.NewName("partner") + ".example";
        var key = Jwk.NewKey();
        await admin.PutAsync("trusted-issuers", new { issuer, jsonWebKeySet = new JsonObject { ["keys"] = new JsonArray(Jwk.Public(key)) }.ToJsonString(), subjectType = "userName", allowedClients = new[] { partner.Id } });
        var audience = (await idp.DiscoveryAsync()).Issuer;
        var assertion = Jwk.Sign(key, issuer, audience, new() { ["sub"] = user.UserName });

        var token = (await partner.TokenAsync(Grant, ("assertion", assertion), ("scope", "orders.read"))).Succeeded();

        Assert.Equal(user.Id, new JsonWebToken(token.AccessToken).Subject);
        Assert.Null(token.RefreshToken);
        (await partner.TokenAsync(Grant, ("assertion", assertion), ("scope", "orders.read"))).Failed("invalid_grant");
        foreach (var wrong in new[]
        {
            Jwk.Sign(Jwk.NewKey(), issuer, audience, new() { ["sub"] = user.UserName }),
            Jwk.Sign(key, "https://other.example", audience, new() { ["sub"] = user.UserName }),
            Jwk.Sign(key, issuer, "https://other.example", new() { ["sub"] = user.UserName }),
            Jwk.Sign(key, issuer, audience, new() { ["sub"] = "nobody" })
        })
        {
            (await partner.TokenAsync(Grant, ("assertion", wrong), ("scope", "orders.read"))).Failed("invalid_grant");
        }
    }
}
