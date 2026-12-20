// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Authorization;

public sealed class PostConsentFormTests(IdPFixture fixture)
{
    [Fact]
    public async Task Grants_the_scopes_ticked_and_goes_on_with_the_authorize_request()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var returnUrl = await FlowTestData.ConsentReturnUrlAsync(browser, clientId);

        var response = await FlowTestData.PostConsentAsync(browser, returnUrl, "allow", remember: false, "profile");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(returnUrl, response.Headers.Location?.ToString());
        var callback = await browser.Get(returnUrl);
        Assert.StartsWith(FlowTestData.RedirectUri + "?code=", callback.Headers.Location?.ToString(), StringComparison.Ordinal);
        // Not remembered: the next request asks again.
        Assert.NotNull(await FlowTestData.ConsentReturnUrlAsync(browser, clientId));
    }

    [Fact]
    public async Task Remembers_the_consent_when_asked()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        await FlowTestData.GrantRememberedConsentAsync(browser, clientId);

        var again = await browser.Get(FlowTestData.AuthorizeUrl(clientId));
        Assert.StartsWith(FlowTestData.RedirectUri + "?code=", again.Headers.Location?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Denies_the_request_and_tells_the_client()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var returnUrl = await FlowTestData.ConsentReturnUrlAsync(browser, clientId);

        var response = await FlowTestData.PostConsentAsync(browser, returnUrl, "deny", remember: false);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(returnUrl, response.Headers.Location?.ToString());
        var callback = await browser.Get(returnUrl);
        Assert.StartsWith(FlowTestData.RedirectUri + "?error=access_denied", callback.Headers.Location?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Asks_again_when_nothing_is_granted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var returnUrl = await FlowTestData.ConsentReturnUrlAsync(browser, clientId, "orders.read");

        var response = await FlowTestData.PostConsentAsync(browser, returnUrl, "allow", remember: false);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("consent", appId);
        Assert.Equal("Choose at least one permission, or deny the request.", model.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Redirects_to_the_error_page_without_an_authorize_request()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/forgot-password");

        var response = await browser.PostForm("/consent", new Dictionary<string, string> { [antiforgery.Key] = antiforgery.Value, ["returnUrl"] = "/account", ["button"] = "allow" });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/error", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Redirects_to_the_login_page_without_a_session()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var returnUrl = await FlowTestData.ConsentReturnUrlAsync(browser, clientId);
        using var anonymous = fixture.CreateBrowser();
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(anonymous, "/login");

        var response = await anonymous.PostForm("/consent", new Dictionary<string, string> { [antiforgery.Key] = antiforgery.Value, ["returnUrl"] = returnUrl, ["button"] = "allow" });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?returnUrl=" + Uri.EscapeDataString(returnUrl), response.Headers.Location?.ToString());
    }
}
