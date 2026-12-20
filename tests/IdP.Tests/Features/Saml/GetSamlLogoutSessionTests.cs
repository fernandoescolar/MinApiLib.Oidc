// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class GetSamlLogoutSessionTests(IdPFixture fixture)
{
    [Fact]
    public async Task Answers_at_once_when_there_is_no_session()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin, saml => saml["logoutResponseUrl"] = "https://answers.example.com/logout");
        using var anonymous = fixture.CreateBrowser();

        var response = await SamlApp.FollowAsync(anonymous, await anonymous.Get(SamlApp.Redirect(app.LogoutRequest("somebody"), SamlApp.LogoutEndpoint)));

        Assert.True(SamlLogoutResponse.Read(await SamlApp.SentAsync(anonymous, response, "https://answers.example.com/logout")).Status.IsSuccess);
    }

    [Fact]
    public async Task Does_not_close_the_session_of_another_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var (signedIn, nameId, _) = await SamlLogoutTestData.SignedInAsync(fixture, admin, app);
        signedIn.Dispose();

        var response = await SamlApp.FollowAsync(admin, await admin.Get(SamlApp.Redirect(app.LogoutRequest(nameId, "_other"), SamlApp.LogoutEndpoint)));

        Assert.Equal(SamlConstants.StatusCodes.UnknownPrincipal, SamlLogoutResponse.Read(await SamlApp.SentAsync(admin, response, app.LogoutUrl)).Status.SubCode);
        Assert.NotNull(await SignIn.SignInTestData.SessionUserAsync(admin));
    }

    [Fact]
    public async Task Shows_the_error_page_when_the_state_is_not_from_here()
    {
        using var browser = fixture.CreateBrowser();

        await SamlApp.AssertErrorPageAsync(await browser.Get("/saml/logout/session?request=x"), "too long");
    }
}
