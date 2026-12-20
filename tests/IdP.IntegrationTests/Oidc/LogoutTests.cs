// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Oidc;

/// <summary>RP-initiated, front-channel and back-channel logout.</summary>
public sealed class LogoutTests(InstallationsFixture installations)
{
    private const string SignedOutUri = "https://app.example.test/signed-out";

    [Theory, EveryDatabase]
    public async Task Signing_out_tells_every_client_of_the_session(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        var user = await admin.CreateUserAsync();
        var clientId = AdminApi.NewName("logout");
        var client = await admin.CreateClientAsync(["authorization_code"], new
        {
            clientId,
            postLogoutRedirectUris = new[] { SignedOutUri },
            frontChannelLogoutUri = "https://app.example.test/front-logout",
            backChannelLogoutUri = installations.Logouts.UriFor(clientId)
        });
        using var browser = idp.OpenBrowser();
        var tokens = await client.SignInAsync(browser, user, "openid");
        var sid = new JsonWebToken(tokens.IdToken).GetClaim("sid").Value;

        var page = (await browser.OpenAsync($"/connect/endsession?id_token_hint={tokens.IdToken}&post_logout_redirect_uri={Uri.EscapeDataString(SignedOutUri)}&state=bye")).Is("logout");

        Assert.Equal(SignedOutUri + "?state=bye", page.Model.GetProperty("postLogoutRedirectUri").GetString());
        var frames = WebUtility.HtmlDecode((await browser.OpenAsync(page.Model.GetProperty("signOutIFrameUrl").GetString()!)).Html);
        Assert.Contains("https://app.example.test/front-logout?sid=" + sid, frames, StringComparison.Ordinal);
        Assert.Contains("iss=" + Uri.EscapeDataString((await idp.DiscoveryAsync()).Issuer), frames, StringComparison.Ordinal);

        var logout = await idp.ValidateAsync(await installations.Logouts.WaitAsync(clientId), clientId, "logout+jwt");
        Assert.Equal((user.Id, sid), (logout.Subject, logout.GetClaim("sid").Value));
        Assert.True(JsonElement.Parse(logout.GetClaim("events").Value).TryGetProperty("http://schemas.openid.net/event/backchannel-logout", out _));
        Assert.False(logout.TryGetClaim("nonce", out _));
        Assert.Equal("login_required", (await browser.OpenAsync(client.Request("openid", ("prompt", "none")).Url)).IsApplication()["error"]);
    }

    [Theory, EveryDatabase]
    public async Task Without_an_identity_token_the_user_is_asked_and_no_address_is_trusted(Database database)
    {
        var idp = await installations.GetAsync(database);
        var admin = await idp.AdminAsync();
        using var browser = idp.OpenBrowser();
        await browser.SignInAsync(await admin.CreateUserAsync());

        var page = (await browser.OpenAsync("/connect/endsession?post_logout_redirect_uri=https%3A%2F%2Fevil.example")).Is("logout");

        Assert.True(page.Model.GetProperty("prompt").GetBoolean());
        (await browser.OpenAsync("/account")).Is("account");
        var signedOut = (await browser.SubmitAsync(page, "/logout", ("logoutId", page["logoutId"] ?? string.Empty))).Is("logout");
        Assert.DoesNotContain("evil", signedOut.Model.ToString(), StringComparison.Ordinal);
        (await browser.OpenAsync("/account")).Is("login");
    }
}
