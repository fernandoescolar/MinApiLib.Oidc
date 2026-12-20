// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class PostSamlLogoutTests(IdPFixture fixture)
{
    [Fact]
    public async Task Accepts_the_forms_of_the_applications_and_answers_with_forms()
    {
        using var admin = await Browser.AdminAsync(fixture);
        static void Post(JsonObject saml) => saml["logoutBinding"] = "post";
        var app = await SamlApp.CreateAsync(admin, Post);
        var other = await SamlApp.CreateAsync(admin, Post);
        var (signedIn, nameId, sessionIndex) = await SamlLogoutTestData.SignedInAsync(fixture, admin, app, other);
        using var browser = signedIn;
        using var withoutCookies = SignIn.SignInTestData.CookielessBrowser(fixture);
        var request = app.LogoutRequest(nameId, sessionIndex);
        SamlSignature.Sign(request, SamlApp.Certificate);

        var received = await SamlApp.PostAsync(withoutCookies, "/saml/logout", request, relayState: "bye");
        var asked = await SamlApp.FollowAsync(browser, received);
        var (url, toOther, _) = await SamlApp.PostedAsync(await SamlApp.FollowAsync(browser, await browser.Get(SamlApp.Path(asked))), "SAMLRequest");
        Assert.Equal(other.LogoutUrl, url);
        Assert.True(SamlSignature.IsValid(toOther, await SamlApp.CertificatesAsync(browser)));

        var response = other.LogoutResponse(toOther.GetAttribute("ID"));
        SamlSignature.Sign(response, SamlApp.Certificate);
        var back = await SamlApp.FollowAsync(browser, await SamlApp.PostAsync(withoutCookies, "/saml/logout", response, "SAMLResponse"));
        var (_, model) = await Pages.ReadAsync(await browser.Get(SamlApp.Path(back)));
        var answer = await SamlApp.PostedAsync(await browser.Get(model.GetProperty("postLogoutRedirectUri").GetString()!));

        Assert.Equal(app.LogoutUrl, answer.Url);
        Assert.Equal("bye", answer.RelayState);
        Assert.Equal("_logout", answer.Xml.GetAttribute("InResponseTo"));
    }
}
