// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class PostSamlSignInTests(IdPFixture fixture)
{
    [Fact]
    public async Task Accepts_the_form_of_the_application_with_the_signature_inside()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin, saml => saml["requireSignedRequests"] = true);
        var request = app.AuthnRequest();
        SamlSignature.Sign(request, SamlApp.Certificate);

        // The browser does not send the session with a form of another site, so the endpoint cannot count on it.
        using var withoutCookies = SignIn.SignInTestData.CookielessBrowser(fixture);
        var received = await SamlApp.PostAsync(withoutCookies, "/saml/sso", request, relayState: "state");
        Assert.Equal(HttpStatusCode.Redirect, received.StatusCode);
        Assert.StartsWith("/saml/sso/callback?request=", SamlApp.Path(received), StringComparison.Ordinal);
        var response = await SamlApp.FollowAsync(admin, received);

        await SamlApp.AssertionAsync(admin, response);
        Assert.Equal("state", (await SamlApp.PostedAsync(response)).RelayState);
    }

    [Fact]
    public async Task Shows_the_error_page_when_there_is_no_message()
    {
        using var browser = fixture.CreateBrowser();

        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostForm("/saml/sso", new() { ["RelayState"] = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostForm("/saml/sso", new() { ["SAMLRequest"] = "no" })).StatusCode);
    }
}
