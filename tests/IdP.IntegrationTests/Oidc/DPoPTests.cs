// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>Tokens bound to a key of the client (DPoP, RFC 9449).</summary>
public sealed class DPoPTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task A_bound_token_only_works_with_the_key(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var client = await admin.CreateClientAsync(["authorization_code"], new { requireDPoP = true, allowOfflineAccess = true });
        var request = client.Request("openid offline_access");
        using var browser = idp.OpenBrowser();
        var code = (await browser.SignInAsync(await admin.CreateUserAsync(), await browser.OpenAsync(request.Url))).IsApplication()["code"]!;
        var discovery = await idp.DiscoveryAsync();
        var (key, tokenUrl, userInfoUrl) = (Jwk.NewKey(), new Uri(discovery.TokenEndpoint), new Uri(discovery.UserInfoEndpoint));
        (string, string)[] form = [("grant_type", "authorization_code"), ("code", code), ("redirect_uri", OidcClient.RedirectUri), ("code_verifier", request.Verifier)];

        var proof = Jwk.Proof(key, "POST", tokenUrl);
        var tokens = (await client.PostAsync("/connect/token", [("DPoP", proof)], form)).Succeeded();

        Assert.Equal("DPoP", tokens.Value("token_type"));
        Assert.Equal(Jwk.Thumbprint(key), JsonElement.Parse(new JsonWebToken(tokens.AccessToken).GetClaim("cnf").Value).GetProperty("jkt").GetString());
        var access = tokens.AccessToken!;
        (await idp.GetAsync("/connect/userinfo", ("Authorization", "DPoP " + access), ("DPoP", Jwk.Proof(key, "GET", userInfoUrl, access)))).Succeeded();
        var other = Jwk.NewKey();
        foreach (var headers in new (string, string)[][]
        {
            [("Authorization", "Bearer " + access)],
            [("Authorization", "DPoP " + access)],
            [("Authorization", "DPoP " + access), ("DPoP", Jwk.Proof(other, "GET", userInfoUrl, access))],
            [("Authorization", "DPoP " + access), ("DPoP", Jwk.Proof(key, "POST", userInfoUrl, access))]
        })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await idp.GetAsync("/connect/userinfo", headers)).Status);
        }

        (string, string)[] refresh = [("grant_type", "refresh_token"), ("refresh_token", tokens.RefreshToken!)];
        (await client.PostAsync("/connect/token", [("DPoP", proof)], refresh)).Failed("invalid_dpop_proof");
        (await client.PostAsync("/connect/token", refresh)).Failed("invalid_request");
        (await client.PostAsync("/connect/token", [("DPoP", Jwk.Proof(key, "POST", tokenUrl))], refresh)).Succeeded();
    }
}
