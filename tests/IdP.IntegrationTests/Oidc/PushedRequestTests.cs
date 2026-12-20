// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>Authorization requests that do not travel in the browser: pushed (PAR, RFC 9126) or signed (JAR, RFC 9101).</summary>
public sealed class PushedRequestTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task A_pushed_request_works_once(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var client = await admin.CreateClientAsync(["authorization_code"], new { requirePushedAuthorization = true });
        var request = client.Request("openid");
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(await admin.CreateUserAsync());
        Assert.NotEqual("app.example.test", (await browser.OpenAsync(request.Url)) is { } direct && direct["code"] != null ? direct.Url.Host : null);

        var pushed = await client.PostAsync("/connect/par", [.. request.Parameters.Where(p => p.Key != "client_id").Select(p => (p.Key, p.Value))]);

        Assert.Equal(HttpStatusCode.Created, pushed.Status);
        var url = $"/connect/authorize?client_id={client.Id}&request_uri={Uri.EscapeDataString(pushed.Value("request_uri")!)}";
        (await request.RedeemAsync(await browser.OpenAsync(url))).Succeeded();
        Assert.Null((await browser.OpenAsync(url))["code"]);
        (await (client with { Secret = "wrong" }).PostAsync("/connect/par", [.. request.Parameters.Where(p => p.Key != "client_id").Select(p => (p.Key, p.Value))])).Failed("invalid_client", HttpStatusCode.Unauthorized);
    }

    [Theory, EveryDatabase]
    public async Task A_signed_request_is_the_one_that_counts(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var client = await admin.CreateClientAsync(["authorization_code"], new { requireRequestObject = true });
        var key = Jwk.NewKey();
        await admin.PostAsync($"clients/{client.Id}/secrets", new { type = "JWK", value = Jwk.Public(key).ToJsonString() });
        var request = client.Request("openid");
        var audience = (await idp.DiscoveryAsync()).Issuer;
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(await admin.CreateUserAsync());

        var signed = Jwk.Sign(key, client.Id, audience, request.Parameters.ToDictionary(p => p.Key, p => (object)p.Value), "oauth-authz-req+jwt");
        var response = await browser.OpenAsync($"/connect/authorize?client_id={client.Id}&response_type=code&scope=openid&request={signed}");

        Assert.Equal(request.State, response.IsApplication()["state"]);
        Assert.NotNull(response["code"]);
        var forged = Jwk.Sign(Jwk.NewKey(), client.Id, audience, request.Parameters.ToDictionary(p => p.Key, p => (object)p.Value), "oauth-authz-req+jwt");
        (await browser.OpenAsync($"/connect/authorize?client_id={client.Id}&response_type=code&scope=openid&request={forged}")).Is("error");
    }
}
