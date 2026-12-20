// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Authorization;

public sealed class GetConsentPageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_client_and_the_scopes_it_asks_for()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = await FlowTestData.CreateConsentClientAsync(admin, "Orders app");
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var returnUrl = await FlowTestData.ConsentReturnUrlAsync(browser, clientId);

        var response = await browser.Get(FlowTestData.ConsentPath(returnUrl));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("consent", appId);
        Assert.Equal(returnUrl, model.GetProperty("returnUrl").GetString());
        Assert.Equal("Orders app", model.GetProperty("client").GetProperty("name").GetString());
        Assert.True(model.GetProperty("allowRemember").GetBoolean());
        var identityScopes = model.GetProperty("identityScopes").EnumerateArray().ToList();
        Assert.True(Assert.Single(identityScopes, s => s.GetProperty("value").GetString() == "openid").GetProperty("required").GetBoolean());
        Assert.Contains(identityScopes, s => s.GetProperty("value").GetString() == "profile");
        Assert.Equal("Read orders", Assert.Single(model.GetProperty("apiScopes").EnumerateArray()).GetProperty("displayName").GetString());
        Assert.False(model.GetProperty("offlineAccess").GetBoolean());
        Assert.Equal(userName, model.GetProperty("userName").GetString());
    }

    [Theory]
    [InlineData("/consent")]
    [InlineData("/consent?returnUrl=%2Faccount")]
    public async Task Redirects_to_the_error_page_without_an_authorize_request(string path)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get(path);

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

        var response = await anonymous.Get(FlowTestData.ConsentPath(returnUrl));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?returnUrl=" + Uri.EscapeDataString(returnUrl), response.Headers.Location?.ToString());
    }
}
