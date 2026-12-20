// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class GetSamlLogoutTests(IdPFixture fixture)
{
    [Fact]
    public async Task Signs_the_user_out_of_everything_when_an_application_asks()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var other = await SamlApp.CreateAsync(admin);
        var (signedIn, nameId, sessionIndex) = await SamlLogoutTestData.SignedInAsync(fixture, admin, app, other);
        using var browser = signedIn;

        var asked = await SamlApp.FollowAsync(browser, await browser.Get(SamlApp.Redirect(app.LogoutRequest(nameId, sessionIndex), SamlApp.LogoutEndpoint, relayState: "bye")));
        Assert.StartsWith("/logout?logoutId=", SamlApp.Path(asked), StringComparison.Ordinal);

        // The request is signed, so nobody asks the user. The other application first.
        var toOther = await SamlApp.FollowAsync(browser, await browser.Get(SamlApp.Path(asked)));
        var request = await SamlApp.SentAsync(browser, toOther, other.LogoutUrl);
        Assert.Null(await SignIn.SignInTestData.SessionUserAsync(browser));
        var back = await SamlLogoutTestData.AnswerAsync(browser, other, request);

        var (appId, model) = await Pages.ReadAsync(await browser.Get(SamlApp.Path(back)));
        Assert.Equal("logout", appId);
        Assert.True(model.GetProperty("returnAutomatically").GetBoolean());
        var answer = SamlLogoutResponse.Read(await SamlApp.SentAsync(browser, await browser.Get(model.GetProperty("postLogoutRedirectUri").GetString()!), app.LogoutUrl));
        Assert.Equal("_logout", answer.InResponseTo);
        Assert.True(answer.Status.IsSuccess);
    }

    [Fact]
    public async Task Asks_the_user_when_the_request_is_not_signed()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var (signedIn, nameId, _) = await SamlLogoutTestData.SignedInAsync(fixture, admin, app);
        using var browser = signedIn;

        var asked = await SamlApp.FollowAsync(browser, await browser.Get(SamlApp.Redirect(app.LogoutRequest(nameId), SamlApp.LogoutEndpoint, signed: false)));

        Assert.True((await Pages.ReadAsync(await browser.Get(SamlApp.Path(asked)))).Model.GetProperty("prompt").GetBoolean());
        Assert.NotNull(await SignIn.SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Shows_the_error_page_when_the_request_is_old_or_there_is_none()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        XmlElement[] requests =
        [
            app.LogoutRequest("x", at: DateTimeOffset.UtcNow.AddHours(-1)),
            app.LogoutRequest("x", at: DateTimeOffset.UtcNow.AddHours(1)),
            app.LogoutRequest("x", notOnOrAfter: DateTimeOffset.UtcNow.AddMinutes(-6))
        ];

        foreach (var request in requests)
        {
            await SamlApp.AssertErrorPageAsync(await admin.Get(SamlApp.Redirect(request, SamlApp.LogoutEndpoint)), "too old");
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Get("/saml/logout")).StatusCode);
    }
}
