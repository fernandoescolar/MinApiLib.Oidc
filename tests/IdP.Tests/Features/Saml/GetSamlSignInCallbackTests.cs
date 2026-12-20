// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Saml;

public sealed class GetSamlSignInCallbackTests(IdPFixture fixture)
{
    [Fact]
    public async Task Shows_the_error_page_when_the_state_is_not_from_here()
    {
        using var admin = await Browser.AdminAsync(fixture);

        await SamlApp.AssertErrorPageAsync(await admin.Get("/saml/sso/callback"), "too long");
        await SamlApp.AssertErrorPageAsync(await admin.Get("/saml/sso/callback?request=CfDJ8made-up"), "too long");
    }

    [Fact]
    public async Task Answers_a_passive_request_without_asking_the_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        using var anonymous = fixture.CreateBrowser();

        Assert.Equal(SamlConstants.StatusCodes.NoPassive, await SamlApp.RefusalAsync(await app.SignInAsync(anonymous, "IsPassive=\"true\"")));
        await SamlApp.AssertionAsync(admin, await app.SignInAsync(admin, "IsPassive=\"true\""));
    }

    [Fact]
    public async Task Asks_for_the_password_again_when_the_application_wants_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var (signedIn, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        signedIn.Dispose();
        using var browser = Security.OldSession.From(fixture, id, TimeSpan.FromMinutes(5));

        var login = await app.SignInAsync(browser, "ForceAuthn=\"true\"");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var returnUrl = System.Web.HttpUtility.ParseQueryString(SamlApp.Path(login).Split('?', 2)[1])["returnUrl"]!;
        // Going on without the password does not work.
        Assert.StartsWith("/login", SamlApp.Path(await browser.Get(returnUrl)), StringComparison.Ordinal);

        using var again = fixture.CreateBrowser();
        await SamlApp.AssertionAsync(again, await SamlApp.FollowAsync(again, await Browser.SignInAsync(again, userName, TestData.Password, returnUrl)));
    }

    [Fact]
    public async Task Asks_for_the_second_factor_when_the_application_wants_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var (browser, _, userName, sharedKey, _) = await AccountTestData.PendingMfaAsync(fixture, admin);
        browser.Dispose();
        var contexts = SamlApp.Contexts(SamlConstants.AuthenticationContexts.RefedsMfa);

        using var strong = fixture.CreateBrowser();
        var login = await app.SignInAsync(strong, content: contexts);
        var returnUrl = System.Web.HttpUtility.ParseQueryString(SamlApp.Path(login).Split('?', 2)[1])["returnUrl"]!;
        var mfa = await Browser.SignInAsync(strong, userName, TestData.Password, returnUrl);
        Assert.Equal(HttpStatusCode.Redirect, mfa.StatusCode);
        var done = await AccountTestData.PostPageFormAsync(strong, SamlApp.Path(mfa), "/login/mfa", new() { ["code"] = Totp.Code(sharedKey), ["returnUrl"] = returnUrl });
        var assertion = await SamlApp.AssertionAsync(strong, await SamlApp.FollowAsync(strong, done));
        Assert.Equal(SamlConstants.AuthenticationContexts.RefedsMfa, SamlApp.Find(assertion, "AuthnContextClassRef")!.InnerText);
    }

    [Fact]
    public async Task Says_that_the_user_cannot_sign_in_so_after_trying()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var login = await app.SignInAsync(browser, content: SamlApp.Contexts(SamlConstants.AuthenticationContexts.RefedsMfa));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var returnUrl = System.Web.HttpUtility.ParseQueryString(SamlApp.Path(login).Split('?', 2)[1])["returnUrl"]!;

        Assert.Equal(SamlConstants.StatusCodes.NoAuthnContext, await SamlApp.RefusalAsync(await browser.Get(returnUrl)));
        Assert.Equal(SamlConstants.StatusCodes.NoAuthnContext, await SamlApp.RefusalAsync(await app.SignInAsync(browser, content: SamlApp.Contexts("urn:oasis:names:tc:SAML:2.0:ac:classes:Smartcard"))));
    }

    [Theory]
    [InlineData("persistent", SamlConstants.NameIdFormats.Persistent)]
    [InlineData("email", SamlConstants.NameIdFormats.EmailAddress)]
    [InlineData("userName", SamlConstants.NameIdFormats.Unspecified)]
    [InlineData("transient", SamlConstants.NameIdFormats.Transient)]
    public async Task Identifies_the_user_as_the_application_is_registered(string userId, string format)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin, saml => saml["userId"] = userId);
        var (signedIn, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await TestData.ChangeUserAsync(fixture, id, async (users, user) =>
        {
            user.EmailConfirmed = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        });

        var first = await SamlApp.AssertionAsync(browser, await app.SignInAsync(browser));
        using var other = fixture.CreateBrowser();
        await Browser.SignInAsync(other, userName, TestData.Password);
        var second = await SamlApp.AssertionAsync(other, await app.SignInAsync(other));

        Assert.Equal(format, SamlApp.Find(first, "NameID")!.GetAttribute("Format"));
        Assert.Equal(userId != "transient", SamlApp.NameId(first) == SamlApp.NameId(second));
        Assert.NotEqual(SamlApp.SessionIndex(first), SamlApp.SessionIndex(second));
        Assert.DoesNotContain(id, first.OuterXml, StringComparison.Ordinal);
        if (userId is "email" or "userName")
        {
            Assert.Equal(userId == "email" ? userName + "@example.com" : userName, SamlApp.NameId(first));
        }
    }

    [Theory]
    [InlineData("aes256Gcm")]
    [InlineData("aes256Cbc")]
    public async Task Encrypts_the_assertion_for_the_application(string algorithm)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin, saml =>
        {
            saml["encryptAssertions"] = true;
            saml["encryptionCertificate"] = SamlApp.Certificate.ExportCertificatePem();
            saml["encryptionAlgorithm"] = algorithm;
            saml["signResponse"] = true;
        });

        var (_, xml, _) = await SamlApp.PostedAsync(await app.SignInAsync(admin));

        Assert.True(SamlSignature.IsValid(xml, await SamlApp.CertificatesAsync(admin)));
        Assert.Null(SamlApp.Find(xml, "Assertion"));
        Assert.DoesNotContain(IdPFixture.AdminUserName, xml.InnerText, StringComparison.Ordinal);
        var values = xml.GetElementsByTagName("CipherValue", "*").OfType<XmlElement>().Select(v => Convert.FromBase64String(v.InnerText)).ToList();
        using var rsa = SamlApp.Certificate.GetRSAPrivateKey()!;
        Assert.Equal(32, rsa.Decrypt(values[0], RSAEncryptionPadding.OaepSHA1).Length);
    }
}
