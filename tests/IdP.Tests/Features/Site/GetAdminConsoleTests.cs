// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Site;

public sealed class GetAdminConsoleTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_console_for_an_administrator()
    {
        using var browser = fixture.CreateBrowser();
        await Browser.SignInAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword);

        var response = await browser.Get("/admin/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("admin", appId);
        Assert.True(model.GetProperty("user").GetProperty("isAdmin").GetBoolean());
    }

    [Fact]
    public async Task Shows_a_message_to_a_user_without_the_admin_role()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/admin");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("message", appId);
        Assert.Equal("Administrators only", model.GetProperty("title").GetString());
        Assert.True(model.GetProperty("error").GetBoolean());
        Assert.Equal("/account", model.GetProperty("linkHref").GetString());
    }

    [Fact]
    public async Task Redirects_to_the_login_page_without_a_session()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/admin/clients");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?returnUrl=%2Fadmin%2Fclients", response.Headers.Location?.ToString());
    }
}
