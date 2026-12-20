// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class GetLogoutPageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Asks_a_signed_in_user_to_confirm()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/logout");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("logout", appId);
        Assert.True(model.GetProperty("prompt").GetBoolean());
        Assert.NotNull(await SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Shows_the_signed_out_page_without_a_session()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/logout");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("logout", appId);
        Assert.False(model.GetProperty("prompt").GetBoolean());
    }
}
