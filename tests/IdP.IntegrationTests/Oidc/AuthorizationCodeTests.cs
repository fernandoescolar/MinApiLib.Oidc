// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>The code flow of OpenID Connect Core 1.0, with PKCE (RFC 7636) and the issuer in the response (RFC 9207).</summary>
public sealed class AuthorizationCodeTests(InstallationsFixture installations)
{
    [Theory, EveryDatabase]
    public async Task A_user_signs_in_and_the_client_gets_valid_tokens(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync(new { firstName = "Ana", lastName = "Ruiz" });
        var client = await admin.CreateClientAsync(["authorization_code"]);
        var request = client.Request("openid profile email");
        using var browser = idp.OpenBrowser();

        var response = await browser.SignInAsync(user, await browser.OpenAsync(request.Url));
        var tokens = (await request.RedeemAsync(response)).Succeeded();

        Assert.Equal(request.State, response["state"]);
        var discovery = await idp.DiscoveryAsync();
        Assert.Equal(discovery.Issuer, response["iss"]);
        var id = await idp.ValidateAsync(tokens.IdToken, client.Id, "JWT");
        Assert.Equal(user.Id, id.Subject);
        Assert.Equal(request.Nonce, id.GetClaim("nonce").Value);
        Assert.Equal(Jwk.HalfHash(tokens.AccessToken!), id.GetClaim("at_hash").Value);
        Assert.True(id.TryGetClaim("auth_time", out _));
        Assert.True(id.TryGetClaim("sid", out _));
        Assert.Equal(["pwd"], id.Claims.Where(c => c.Type == "amr").Select(c => c.Value));

        Assert.Equal("Bearer", tokens.Value("token_type"));
        var userInfo = (await idp.GetAsync("/connect/userinfo", ("Authorization", "Bearer " + tokens.AccessToken))).Succeeded();
        Assert.Equal(user.Id, userInfo.Value("sub"));
        Assert.Equal("Ana Ruiz", userInfo.Value("name"));
        Assert.Equal(user.UserName + "@example.test", userInfo.Value("email"));
    }

    [Theory, EveryDatabase]
    public async Task A_code_works_once_and_with_its_verifier(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var client = await admin.CreateClientAsync(["authorization_code"]);
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(await admin.CreateUserAsync());

        var stolen = client.Request("openid");
        var code = (await browser.OpenAsync(stolen.Url)).IsApplication()["code"]!;
        (await client.TokenAsync("authorization_code", ("code", code), ("redirect_uri", OidcClient.RedirectUri), ("code_verifier", client.Request("openid").Verifier))).Failed("invalid_grant");

        var request = client.Request("openid");
        var response = await browser.OpenAsync(request.Url);
        (await request.RedeemAsync(response)).Succeeded();
        (await request.RedeemAsync(response)).Failed("invalid_grant");
    }

    [Theory, EveryDatabase]
    public async Task Wrong_requests_are_refused(Database database)
    {
        var idp = await installations.GetAsync(database);
        var client = await (await idp.AdminAsync()).CreateClientAsync(["authorization_code"]);
        using var browser = idp.OpenBrowser();

        // The server shows these errors itself, and never goes to an address that is not registered.
        (await browser.OpenAsync(client.Request("openid", ("redirect_uri", OidcClient.RedirectUri + "/other")).Url)).Is("error");
        (await browser.OpenAsync(client.Request("openid", ("code_challenge", null), ("code_challenge_method", null)).Url)).Is("error");
        (await browser.OpenAsync(client.Request("openid unknown").Url)).Is("error");
        Assert.Equal("login_required", (await browser.OpenAsync(client.Request("openid", ("prompt", "none")).Url)).IsApplication()["error"]);
        var userInfo = await idp.GetAsync("/connect/userinfo", ("Authorization", "Bearer wrong"));
        Assert.Equal(HttpStatusCode.Unauthorized, userInfo.Status);
        Assert.Contains("invalid_token", userInfo.Challenge, StringComparison.Ordinal);
    }

    [Theory, EveryDatabase]
    public async Task The_session_answers_unless_the_client_wants_a_new_sign_in(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync();
        var client = await admin.CreateClientAsync(["authorization_code"]);
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(user);

        Assert.NotNull((await browser.OpenAsync(client.Request("openid", ("prompt", "none")).Url)).IsApplication()["code"]);
        (await browser.OpenAsync(client.Request("openid", ("prompt", "login")).Url)).Is("login");
        await Task.Delay(TimeSpan.FromSeconds(2.1), TestContext.Current.CancellationToken);
        (await browser.OpenAsync(client.Request("openid", ("max_age", "1")).Url)).Is("login");
    }

    [Theory, EveryDatabase]
    public async Task The_response_can_be_a_form(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var client = await admin.CreateClientAsync(["authorization_code"]);
        var request = client.Request("openid", ("response_mode", "form_post"));
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(await admin.CreateUserAsync());

        var page = await browser.OpenAsync(request.Url);

        Assert.Contains($"action='{OidcClient.RedirectUri}'", page.Html, StringComparison.Ordinal);
        var code = WebUtility.HtmlDecode(Regex.Match(page.Html, "name='code' value='([^']+)'").Groups[1].Value);
        (await client.TokenAsync("authorization_code", ("code", code), ("redirect_uri", OidcClient.RedirectUri), ("code_verifier", request.Verifier))).Succeeded();
    }
}
