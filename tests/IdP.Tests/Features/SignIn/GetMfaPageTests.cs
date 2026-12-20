// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class GetMfaPageTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_second_factor_page_of_the_pending_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, _, userName, _, _) = await AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;

        var response = await browser.Get("/login/mfa");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("mfa", appId);
        Assert.Equal(userName, model.GetProperty("userName").GetString());
        Assert.Equal(JsonValueKind.Null, model.GetProperty("error").ValueKind);
    }

    [Fact]
    public async Task Redirects_to_the_login_page_without_a_pending_sign_in()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/login/mfa");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", response.Headers.Location?.ToString());
    }
}
