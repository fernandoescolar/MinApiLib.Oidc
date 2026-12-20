// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Site;

public sealed class GetAccountConsoleTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_console_of_the_signed_in_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/account/security");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("account", appId);
        Assert.Equal(id, model.GetProperty("user").GetProperty("id").GetString());
        Assert.Equal(userName, model.GetProperty("user").GetProperty("userName").GetString());
        Assert.False(model.GetProperty("user").GetProperty("isAdmin").GetBoolean());
        Assert.Equal("X-XSRF-TOKEN", Pages.Antiforgery(model).HeaderName);
    }

    [Fact]
    public async Task Redirects_to_the_login_page_without_a_session()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/account/security?tab=keys");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?returnUrl=" + Uri.EscapeDataString("/account/security?tab=keys"), response.Headers.Location?.ToString());
    }
}
