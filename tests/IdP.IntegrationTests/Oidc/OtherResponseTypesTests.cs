// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>The hybrid flow, and what OAuth 2.1 leaves out and a client can still turn on: the implicit flow and the password grant.</summary>
public sealed class OtherResponseTypesTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task The_hybrid_flow_gives_an_identity_token_with_the_code(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var client = await admin.CreateClientAsync(["hybrid"]);
        var request = client.Request("openid", ("response_type", "code id_token"), ("response_mode", "fragment"));
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(await admin.CreateUserAsync());

        var response = (await browser.OpenAsync(request.Url)).IsApplication();

        var id = await idp.ValidateAsync(response["id_token"], client.Id, "JWT");
        Assert.Equal(request.Nonce, id.GetClaim("nonce").Value);
        Assert.Equal(Jwk.HalfHash(response["code"]!), id.GetClaim("c_hash").Value);
        (await request.RedeemAsync(response)).Succeeded();
    }

    [Theory, EveryDatabase]
    public async Task The_implicit_flow_needs_the_client_to_allow_it(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(await admin.CreateUserAsync());
        (string, string?)[] implicitFlow = [("response_type", "id_token token"), ("response_mode", "fragment"), ("code_challenge", null), ("code_challenge_method", null)];

        var refused = await browser.OpenAsync((await admin.CreateClientAsync(["authorization_code"])).Request("openid", implicitFlow).Url);
        Assert.Null(refused["access_token"]);
        var client = await admin.CreateClientAsync(["implicit"], new { allowImplicitFlow = true, allowAccessTokensViaBrowser = true, requireClientSecret = false });
        var response = (await browser.OpenAsync(client.Request("openid", implicitFlow).Url)).IsApplication();

        var id = await idp.ValidateAsync(response["id_token"], client.Id, "JWT");
        Assert.Equal(Jwk.HalfHash(response["access_token"]!), id.GetClaim("at_hash").Value);
    }

    [Theory, EveryDatabase]
    public async Task The_password_grant_needs_the_client_to_allow_it(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync();
        var client = await admin.CreateClientAsync(["password"], new { allowResourceOwnerPasswordFlow = true });

        var tokens = (await client.TokenAsync("password", ("username", user.UserName), ("password", user.Password), ("scope", "openid"))).Succeeded();

        Assert.Equal(user.Id, new JsonWebToken(tokens.AccessToken).Subject);
        (await client.TokenAsync("password", ("username", user.UserName), ("password", "wrong"), ("scope", "openid"))).Failed("invalid_grant");
        (await (await admin.CreateClientAsync(["client_credentials"])).TokenAsync("password", ("username", user.UserName), ("password", user.Password))).Failed("unauthorized_client");
    }
}
