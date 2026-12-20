// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>The user decides what a client gets.</summary>
public sealed class ConsentTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task The_user_allows_a_part_or_denies(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var client = await admin.CreateClientAsync(["authorization_code"], new { requireConsent = true });
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(await admin.CreateUserAsync());
        var request = client.Request("openid profile orders.read");

        var consent = (await browser.OpenAsync(request.Url)).Is("consent");
        var denied = await browser.SubmitAsync(consent, "/consent", ("returnUrl", consent["returnUrl"]!), ("button", "deny"));
        Assert.Equal("access_denied", denied.IsApplication()["error"]);

        request = client.Request("openid profile orders.read");
        consent = (await browser.OpenAsync(request.Url)).Is("consent");
        var allowed = await browser.SubmitAsync(consent, "/consent", ("returnUrl", consent["returnUrl"]!), ("button", "allow"), ("remember", "true"), ("scopes", "openid"), ("scopes", "orders.read"));
        var tokens = (await request.RedeemAsync(allowed)).Succeeded();

        Assert.Equal(["openid", "orders.read"], tokens.Value("scope")!.Split(' ').Order());
        // It is remembered for what was allowed, and asked again for the rest.
        Assert.NotNull((await browser.OpenAsync(client.Request("openid orders.read").Url)).IsApplication()["code"]);
        Assert.Equal("consent_required", (await browser.OpenAsync(client.Request("openid profile orders.read", ("prompt", "none")).Url)).IsApplication()["error"]);
    }
}
