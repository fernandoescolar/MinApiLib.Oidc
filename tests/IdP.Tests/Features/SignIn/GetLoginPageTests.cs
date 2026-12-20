// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class GetLoginPageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_login_page()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/login?returnUrl=%2Faccount%2Fsecurity&error=" + Uri.EscapeDataString("The external sign-in failed."));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("login", appId);
        Assert.Equal("/account/security", model.GetProperty("returnUrl").GetString());
        Assert.Equal("The external sign-in failed.", model.GetProperty("error").GetString());
        Assert.True(model.GetProperty("registrationEnabled").GetBoolean());
        Assert.True(model.GetProperty("localLogin").GetBoolean());
        Assert.Equal(JsonValueKind.Null, model.GetProperty("clientName").ValueKind);
    }

    [Fact]
    public async Task Does_not_show_the_text_that_a_link_brings()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/login?error=Call+555+0100&message=Call+555+0100");

        Assert.DoesNotContain("0100", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Asks_a_signed_in_user_again_with_prompt_login()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/login?returnUrl=%2Faccount%2Fsecurity&prompt=login");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("login", appId);
        Assert.Equal("Sign in again to go on.", model.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Shows_the_client_of_the_authorize_request()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin, "Shown client");
        using var browser = fixture.CreateBrowser();
        var returnUrl = await SignInTestData.LoginReturnUrlAsync(browser, FlowTestData.AuthorizeUrl(clientId) + "&login_hint=ada");

        var response = await browser.Get("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));

        var (_, model) = await Pages.ReadAsync(response);
        Assert.Equal("Shown client", model.GetProperty("clientName").GetString());
        Assert.Equal("ada", model.GetProperty("loginHint").GetString());
        Assert.False(model.GetProperty("requiresPasskey").GetBoolean());
    }

    [Fact]
    public async Task Redirects_to_the_plain_login_page_when_the_return_url_leaves_the_server()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/login?returnUrl=" + Uri.EscapeDataString("https://evil.example.com"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Returns_a_signed_in_user_straight_back()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var back = await browser.Get("/login?returnUrl=%2Faccount%2Fsecurity");
        var home = await browser.Get("/login");

        Assert.Equal("/account/security", back.Headers.Location?.ToString());
        Assert.Equal("/account", home.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Sends_the_browser_to_the_provider_the_client_asks_for()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/identity-providers/{alias}", new { showOnLoginPage = true })).StatusCode);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        using var browser = fixture.CreateBrowser();
        var returnUrl = await SignInTestData.LoginReturnUrlAsync(browser, FlowTestData.AuthorizeUrl(clientId) + "&acr_values=idp:" + alias);

        var response = await browser.Get("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith($"/external/challenge?scheme={alias}&returnUrl=", response.Headers.Location?.ToString(), StringComparison.Ordinal);
    }
}
