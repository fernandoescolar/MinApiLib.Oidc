// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>Token exchange (RFC 8693): an API calls another one on behalf of the user.</summary>
public sealed class TokenExchangeTests(InstallationsFixture installations)
{
    private const string AccessTokenType = "urn:ietf:params:oauth:token-type:access_token";
    private const string Grant = "urn:ietf:params:oauth:grant-type:token-exchange";

    [Theory, EveryDatabase]
    public async Task An_API_gets_a_token_for_the_user_that_names_the_actor(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync();
        var subject = await (await admin.CreateClientAsync(["authorization_code"])).SignInAsync(user, "openid orders.read");
        var api = await admin.CreateClientAsync([Grant, "client_credentials"], new { allowedScopes = new[] { "orders.write" } });
        var actor = (await api.TokenAsync("client_credentials")).Succeeded();

        var exchanged = (await api.TokenAsync(Grant, ("subject_token", subject.AccessToken!), ("subject_token_type", AccessTokenType), ("actor_token", actor.AccessToken!),
            ("actor_token_type", AccessTokenType), ("scope", "orders.write"))).Succeeded();

        Assert.Equal(AccessTokenType, exchanged.Value("issued_token_type"));
        var claims = new JsonWebToken(exchanged.AccessToken);
        Assert.Equal(user.Id, claims.Subject);
        Assert.Equal("orders.write", claims.GetClaim("scope").Value);
        Assert.Equal(api.Id, JsonElement.Parse(claims.GetClaim("act").Value).GetProperty("client_id").GetString());
        (await api.TokenAsync(Grant, ("subject_token", "wrong"), ("subject_token_type", AccessTokenType))).Failed("invalid_grant");
    }
}
