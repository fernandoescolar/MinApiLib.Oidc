// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class GetSamlLogoutNextTests(IdPFixture fixture)
{
    [Fact]
    public async Task Visits_every_application_after_the_user_signs_out_here()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var apps = new[] { await SamlApp.CreateAsync(admin), await SamlApp.CreateAsync(admin) };
        var silent = await SamlApp.CreateAsync(admin, saml => saml["logoutUrl"] = null);
        var (signedIn, _, _) = await SamlLogoutTestData.SignedInAsync(fixture, admin, [.. apps, silent]);
        using var browser = signedIn;

        var response = await SamlApp.FollowAsync(browser, await AccountTestData.PostPageFormAsync(browser, "/logout", "/logout", []));
        foreach (var app in apps.OrderBy(a => a.ClientId, StringComparer.Ordinal))
        {
            var request = await SamlApp.SentAsync(browser, response, app.LogoutUrl);
            Assert.Single(SamlLogoutRequest.Read(request).SessionIndexes);
            response = await SamlLogoutTestData.AnswerAsync(browser, app, request);
        }

        Assert.StartsWith("/logout?logoutId=", SamlApp.Path(response), StringComparison.Ordinal);
        Assert.False((await Pages.ReadAsync(await browser.Get(SamlApp.Path(response)))).Model.GetProperty("prompt").GetBoolean());
        Assert.Null(await SignIn.SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Goes_to_the_logout_page_when_there_is_no_logout()
    {
        using var browser = fixture.CreateBrowser();

        Assert.Equal("/logout", SamlApp.Path(await browser.Get("/saml/logout/next")));
    }
}
