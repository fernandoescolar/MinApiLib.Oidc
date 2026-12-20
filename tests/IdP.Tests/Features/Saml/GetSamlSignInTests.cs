// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class GetSamlSignInTests(IdPFixture fixture)
{
    [Fact]
    public async Task Sends_an_anonymous_user_to_the_login_page_and_then_the_assertion_to_the_application()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);
        using var browser = fixture.CreateBrowser();

        var login = await app.SignInAsync(browser, relayState: "a page");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var returnUrl = System.Web.HttpUtility.ParseQueryString(SamlApp.Path(login).Split('?', 2)[1])["returnUrl"]!;
        var (_, model) = await Pages.ReadAsync(await browser.Get(SamlApp.Path(login)));
        Assert.Equal("App " + app.ClientId, model.GetProperty("clientName").GetString());
        var signedIn = await Browser.SignInAsync(browser, userName, TestData.Password, returnUrl);
        var response = await SamlApp.FollowAsync(browser, signedIn);

        var (url, xml, relayState) = await SamlApp.PostedAsync(response);
        Assert.Equal(app.Acs, url);
        Assert.Equal("a page", relayState);
        Assert.Equal("_request", xml.GetAttribute("InResponseTo"));
        var assertion = await SamlApp.AssertionAsync(browser, response);
        Assert.Equal(SamlApp.IdP, SamlApp.Find(assertion, "Issuer")!.InnerText);
        Assert.Equal(app.EntityId, SamlApp.Find(assertion, "Audience")!.InnerText);
        Assert.Equal([userName], SamlApp.Values(assertion, "login"));
        Assert.NotEqual(id, SamlApp.NameId(assertion));
        Assert.Equal(SamlConstants.AuthenticationContexts.PasswordProtectedTransport, SamlApp.Find(assertion, "AuthnContextClassRef")!.InnerText);
        Assert.Contains("script-src 'sha256-", Assert.Single(response.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
        var events = await admin.GetJson($"/api/admin/users/{id}/events");
        Assert.Contains(events.EnumerateArray(), e => e.GetProperty("name").GetString() == "SAML Sign-in Success");
    }

    [Fact]
    public async Task Answers_to_the_address_with_the_index_that_the_application_asks_for()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);

        Assert.Equal(app.Acs + "2", (await SamlApp.PostedAsync(await app.SignInAsync(admin, "AssertionConsumerServiceIndex=\"5\""))).Url);
        Assert.Equal(app.Acs + "2", (await SamlApp.PostedAsync(await app.SignInAsync(admin, $"AssertionConsumerServiceURL=\"{app.Acs}2\""))).Url);
        Assert.Equal(app.Acs, (await SamlApp.PostedAsync(await app.SignInAsync(admin))).Url);
        await SamlApp.AssertErrorPageAsync(await app.SignInAsync(admin, "AssertionConsumerServiceIndex=\"9\""), "not registered");
    }

    [Fact]
    public async Task Shows_the_error_page_when_there_is_no_message()
    {
        using var browser = fixture.CreateBrowser();

        Assert.Equal(HttpStatusCode.BadRequest, (await browser.Get("/saml/sso")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.Get("/saml/sso?SAMLRequest=%00")).StatusCode);
    }

    [Fact]
    public async Task Shows_the_error_page_when_the_application_is_unknown_or_disabled()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);

        var unknown = await admin.Get(SamlApp.Redirect(app.AuthnRequest(issuer: "https://unknown.example.com")));
        var body = SamlApp.Body(app.ClientId);
        body["enabled"] = false;
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/clients/{app.ClientId}", body)).StatusCode);
        var disabled = await app.SignInAsync(admin);

        await SamlApp.AssertErrorPageAsync(unknown, "not registered");
        await SamlApp.AssertErrorPageAsync(disabled, "disabled");
    }

    [Fact]
    public async Task Refuses_an_identifier_other_than_the_registered_one()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);

        var refused = await app.SignInAsync(admin, content: SamlApp.NameIdPolicy(SamlConstants.NameIdFormats.EmailAddress));
        var unspecified = await app.SignInAsync(admin, content: SamlApp.NameIdPolicy(SamlConstants.NameIdFormats.Unspecified));

        Assert.Equal(SamlConstants.StatusCodes.InvalidNameIdPolicy, await SamlApp.RefusalAsync(refused));
        await SamlApp.AssertionAsync(admin, unspecified);
    }
}
