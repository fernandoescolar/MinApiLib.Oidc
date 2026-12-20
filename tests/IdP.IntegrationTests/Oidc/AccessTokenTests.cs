// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>Access tokens as JWTs (RFC 9068) or references, their introspection (RFC 7662), revocation (RFC 7009) and audience (RFC 8707).</summary>
public sealed class AccessTokenTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task A_JWT_has_the_profile_of_access_tokens(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var (api, _, scope) = await CreateApiAsync(admin);
        var client = await admin.CreateClientAsync(["client_credentials"], new { allowedScopes = new[] { scope } });

        var token = (await client.TokenAsync("client_credentials", ("scope", scope))).Succeeded();

        var claims = await idp.ValidateAsync(token.AccessToken, api, "at+jwt");
        Assert.Equal(client.Id, claims.GetClaim("client_id").Value);
        Assert.Equal(scope, claims.GetClaim("scope").Value);
        Assert.True(claims.TryGetClaim("jti", out _));
        Assert.True(claims.TryGetClaim("iat", out _));
        (await client.TokenAsync("client_credentials", ("scope", "orders.read"))).Failed("invalid_scope");
    }

    [Theory, EveryDatabase("jwt", "reference")]
    public async Task An_API_introspects_a_token_until_the_client_revokes_it(Database database, string accessTokenType)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var (api, apiSecret, scope) = await CreateApiAsync(admin);
        var client = await admin.CreateClientAsync(["client_credentials"], new { allowedScopes = new[] { scope }, accessTokenType });
        var token = (await client.TokenAsync("client_credentials", ("scope", scope))).AccessToken!;
        Assert.Equal(accessTokenType == "jwt", token.Contains('.', StringComparison.Ordinal));
        var resource = new OidcClient(idp, api, apiSecret);

        var active = (await resource.PostAsync("/connect/introspect", ("token", token))).Succeeded();
        Assert.Equal("True", active.Value("active"));
        Assert.Equal(client.Id, active.Value("client_id"));
        Assert.Equal("False", (await resource.PostAsync("/connect/introspect", ("token", "wrong"))).Succeeded().Value("active"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await (resource with { Secret = "wrong" }).PostAsync("/connect/introspect", ("token", token))).Status);

        (await client.PostAsync("/connect/revocation", ("token", token), ("token_type_hint", "access_token"))).Succeeded();

        // Only references can be revoked: a JWT is valid until it expires.
        Assert.Equal(accessTokenType == "jwt" ? "True" : "False", (await resource.PostAsync("/connect/introspect", ("token", token))).Value("active"));
    }

    [Theory, EveryDatabase]
    public async Task A_resource_indicator_narrows_the_audience(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var (orders, _, ordersScope) = await CreateApiAsync(admin, "urn:orders");
        var (stock, _, stockScope) = await CreateApiAsync(admin, "urn:stock");
        var client = await admin.CreateClientAsync(["client_credentials"], new { allowedScopes = new[] { ordersScope, stockScope } });
        var scope = ordersScope + " " + stockScope;

        var both = (await client.TokenAsync("client_credentials", ("scope", scope))).Succeeded();
        var one = (await client.TokenAsync("client_credentials", ("scope", scope), ("resource", orders))).Succeeded();

        Assert.Equal(new[] { orders, stock }.Order(), new JsonWebToken(both.AccessToken).Audiences.Order());
        Assert.Equal([orders], new JsonWebToken(one.AccessToken).Audiences);
        (await client.TokenAsync("client_credentials", ("scope", scope), ("resource", "urn:unknown"))).Failed("invalid_target");
    }

    private static async Task<(string Name, string Secret, string Scope)> CreateApiAsync(AdminApi admin, string prefix = "api")
    {
        var name = AdminApi.NewName(prefix);
        var scope = name.Replace(':', '.') + ".read";
        await admin.PutAsync("api-scopes/" + scope, new { });
        await admin.PutAsync("api-resources/" + Uri.EscapeDataString(name), new { scopes = new[] { scope } });
        return (name, (await admin.PostAsync($"api-resources/{Uri.EscapeDataString(name)}/secrets", new { })).Value("value")!, scope);
    }
}
