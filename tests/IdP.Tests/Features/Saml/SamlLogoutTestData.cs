// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

/// <summary>A user who is signed in to applications of SAML.</summary>
internal static class SamlLogoutTestData
{
    public static async Task<(HttpClient Browser, string NameId, string SessionIndex)> SignedInAsync(IdPFixture fixture, HttpClient admin, params SamlApp[] apps)
    {
        var (browser, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        XmlElement? first = null;
        foreach (var app in apps)
        {
            var assertion = await SamlApp.AssertionAsync(browser, await app.SignInAsync(browser));
            first ??= assertion;
        }

        return (browser, SamlApp.NameId(first!), SamlApp.SessionIndex(first!));
    }

    /// <summary>The application answers the logout request it got; the answer is where the browser goes next.</summary>
    public static async Task<HttpResponseMessage> AnswerAsync(HttpClient browser, SamlApp app, SamlMessage request)
        => await SamlApp.FollowAsync(browser, await browser.Get(SamlApp.Redirect(app.LogoutResponse(request.Xml.GetAttribute("ID")), SamlApp.LogoutEndpoint, isResponse: true)));
}
