// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>Tokens signed with ML-DSA (RFC 9964) and bound to keys of the same kind, for the clients and APIs that ask for it.</summary>
public sealed class PostQuantumTests(InstallationsFixture installations)
{
    private const string Algorithm = "ML-DSA-65";

    [Theory, EveryDatabase]
    public async Task A_user_signs_in_and_calls_an_API_with_post_quantum_signatures_only(Database database)
    {
        var key = Jwk.NewPostQuantumKey();
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync();
        var api = AdminApi.NewName("api");
        await admin.PutAsync("api-scopes/" + api, new { });
        await admin.PutAsync("api-resources/" + api, new { scopes = new[] { api }, allowedAccessTokenSigningAlgorithms = new[] { Algorithm } });
        var client = await admin.CreateClientAsync(["authorization_code"], new { requireDPoP = true, allowedScopes = new[] { "openid", api }, allowedIdentityTokenSigningAlgorithms = new[] { Algorithm } });
        var request = client.Request("openid " + api);
        using var browser = idp.OpenBrowser();
        var code = (await browser.SignInAsync(user, await browser.OpenAsync(request.Url))).IsApplication()["code"]!;
        var discovery = await idp.DiscoveryAsync();

        var tokens = (await client.PostAsync("/connect/token", [("DPoP", Jwk.Proof(key, "POST", new Uri(discovery.TokenEndpoint)))],
            ("grant_type", "authorization_code"), ("code", code), ("redirect_uri", OidcClient.RedirectUri), ("code_verifier", request.Verifier))).Succeeded();

        var id = await idp.ValidateAsync(tokens.IdToken, client.Id, "JWT");
        Assert.Equal(Algorithm, id.Alg);
        Assert.Equal(user.Id, id.Subject);
        Assert.Equal(Jwk.PostQuantumHalfHash(tokens.AccessToken!), id.GetClaim("at_hash").Value);
        Assert.Equal(Algorithm, (await idp.ValidateAsync(tokens.AccessToken, api, "at+jwt")).Alg);
        // The token and the proof are the longest headers a client sends.
        var userInfo = await idp.GetAsync("/connect/userinfo", ("Authorization", "DPoP " + tokens.AccessToken), ("DPoP", Jwk.Proof(key, "GET", new Uri(discovery.UserInfoEndpoint), tokens.AccessToken)));
        Assert.Equal(user.Id, userInfo.Succeeded().Value("sub"));
    }

    [Theory, EveryDatabase]
    public async Task The_rest_still_get_RS256(Database database)
    {
        var idp = await installations.GetAsync(database);
        var client = await (await idp.AdminAsync()).CreateClientAsync(["client_credentials"]);

        var token = (await client.TokenAsync("client_credentials", ("scope", SeededClient.Scope))).Succeeded();

        Assert.Equal("RS256", new JsonWebToken(token.AccessToken).Alg);
    }
}
