// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>Attacks on the applications of SAML: to get the assertion of somebody else, to be somebody else, or to close their session.</summary>
public sealed class SamlAttackTests(IdPFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_assertion_never_goes_to_an_address_that_is_not_registered()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);

        foreach (var url in new[] { "https://evil.example.com/acs", app.Acs + "/../evil", app.Acs + "?x=1", app.Acs.ToUpperInvariant(), app.Acs + "@evil.example.com" })
        {
            await SamlApp.AssertErrorPageAsync(await app.SignInAsync(admin, $"AssertionConsumerServiceURL=\"{url}\""), "not registered");
        }
    }

    [Fact]
    public async Task An_application_that_signs_gets_nothing_with_a_request_that_it_did_not_sign()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin, saml => saml["requireSignedRequests"] = true);
        var signed = SamlApp.Redirect(app.AuthnRequest(), relayState: "mine");

        await SamlApp.AssertErrorPageAsync(await admin.Get(SamlApp.Redirect(app.AuthnRequest(), signed: false)), "must sign");
        await SamlApp.AssertErrorPageAsync(await admin.Get(SamlApp.Redirect(app.AuthnRequest(), certificate: SamlApp.OtherCertificate)), "signature");
        await SamlApp.AssertErrorPageAsync(await admin.Get(signed.Replace("RelayState=mine", "RelayState=evil", StringComparison.Ordinal)), "signature");
        await SamlApp.AssertErrorPageAsync(await SamlApp.PostAsync(admin, "/saml/sso", app.AuthnRequest()), "must sign");
        Assert.Equal(HttpStatusCode.Redirect, (await admin.Get(signed)).StatusCode);
    }

    [Fact]
    public async Task A_wrong_signature_is_refused_even_when_the_application_does_not_need_one()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);

        await SamlApp.AssertErrorPageAsync(await admin.Get(SamlApp.Redirect(app.AuthnRequest(), certificate: SamlApp.OtherCertificate)), "signature");
    }

    [Fact]
    public async Task A_signed_message_cannot_hide_another_one()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin, saml => saml["requireSignedRequests"] = true);
        var signed = app.AuthnRequest("_real");
        SamlSignature.Sign(signed, SamlApp.Certificate);

        // Signature wrapping: the signed request travels inside a forged one, which takes its signature.
        var forged = app.AuthnRequest("_forged", "ForceAuthn=\"false\"");
        forged.AppendChild(forged.OwnerDocument.ImportNode(SamlApp.Find(signed, "Signature")!, deep: true));
        var extensions = forged.OwnerDocument.CreateElement("samlp", "Extensions", "urn:oasis:names:tc:SAML:2.0:protocol");
        extensions.AppendChild(forged.OwnerDocument.ImportNode(signed, deep: true));
        forged.AppendChild(extensions);

        Assert.Equal(HttpStatusCode.BadRequest, (await SamlApp.PostAsync(admin, "/saml/sso", forged)).StatusCode);

        signed.SetAttribute("ForceAuthn", "true");
        Assert.Equal(HttpStatusCode.BadRequest, (await SamlApp.PostAsync(admin, "/saml/sso", signed)).StatusCode);
    }

    [Fact]
    public async Task A_message_with_a_document_type_is_refused()
    {
        using var browser = fixture.CreateBrowser();
        const string xml = "<!DOCTYPE a [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><samlp:AuthnRequest xmlns:samlp=\"urn:oasis:names:tc:SAML:2.0:protocol\" ID=\"_1\">&x;</samlp:AuthnRequest>";

        var response = await browser.PostForm("/saml/sso", new() { ["SAMLRequest"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(xml)) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("root:", await response.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_message_for_another_server_is_refused()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);

        await SamlApp.AssertErrorPageAsync(await app.SignInAsync(admin, "Destination=\"https://other-idp.example.com/saml/sso\""), "another server");
        Assert.Equal(HttpStatusCode.OK, (await app.SignInAsync(admin, $"Destination=\"{SamlApp.SignInUrl}\"")).StatusCode);
    }

    [Fact]
    public async Task Nobody_is_the_owner_of_an_address_that_they_did_not_verify()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var byEmail = await SamlApp.CreateAsync(admin, saml => saml["userId"] = "email");
        var byName = await SamlApp.CreateAsync(admin, saml => saml["userId"] = "userName");
        var persistent = await SamlApp.CreateAsync(admin);
        var (signedIn, id, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var victim = Features.TestData.NewName("boss") + "@example.com";
        await ChangeAsync(id, user =>
        {
            user.Email = victim;
            user.EmailConfirmed = false;
            user.UserName = victim;
        });

        Assert.Equal(SamlConstants.StatusCodes.AuthnFailed, await SamlApp.RefusalAsync(await byEmail.SignInAsync(browser)));
        Assert.Equal(SamlConstants.StatusCodes.AuthnFailed, await SamlApp.RefusalAsync(await byName.SignInAsync(browser)));
        Assert.Empty(SamlApp.Values(await SamlApp.AssertionAsync(browser, await persistent.SignInAsync(browser)), "mail"));

        await ChangeAsync(id, user => user.EmailConfirmed = true);
        Assert.Equal(victim, SamlApp.NameId(await SamlApp.AssertionAsync(browser, await byEmail.SignInAsync(browser))));
        Assert.Equal(victim, SamlApp.NameId(await SamlApp.AssertionAsync(browser, await byName.SignInAsync(browser))));
        Assert.Equal([victim], SamlApp.Values(await SamlApp.AssertionAsync(browser, await persistent.SignInAsync(browser)), "mail"));
    }

    [Fact]
    public async Task A_disabled_user_gets_no_assertion_with_the_session_they_had()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var (signedIn, id, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await SamlApp.AssertionAsync(browser, await app.SignInAsync(browser));

        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{id}", new { enabled = false })).StatusCode);

        Assert.StartsWith("/login", SamlApp.Path(await app.SignInAsync(browser)), StringComparison.Ordinal);
        Assert.Equal(SamlConstants.StatusCodes.NoPassive, await SamlApp.RefusalAsync(await app.SignInAsync(browser, "IsPassive=\"true\"")));
    }

    [Fact]
    public async Task Markup_in_what_an_application_sends_stays_text()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        const string attack = "\"><script>alert(1)</script>";

        var response = await app.SignInAsync(admin, relayState: attack);

        Assert.DoesNotContain("<script>alert", await response.Text(), StringComparison.Ordinal);
        Assert.Equal(attack, (await SamlApp.PostedAsync(response)).RelayState);
    }

    [Fact]
    public async Task Nobody_closes_a_session_with_a_forged_logout()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);
        var (signedIn, nameId, sessionIndex) = await Features.Saml.SamlLogoutTestData.SignedInAsync(fixture, admin, app);
        using var browser = signedIn;
        var request = app.LogoutRequest(nameId, sessionIndex);

        await SamlApp.AssertErrorPageAsync(await browser.Get(SamlApp.Redirect(request, SamlApp.LogoutEndpoint, certificate: SamlApp.OtherCertificate)), "signature");
        var unsigned = await SamlApp.FollowAsync(browser, await SamlApp.PostAsync(browser, "/saml/logout", request));
        Assert.True((await Pages.ReadAsync(await browser.Get(SamlApp.Path(unsigned)))).Model.GetProperty("prompt").GetBoolean());
        await browser.Get("/saml/logout/next");

        Assert.NotNull(await Features.SignIn.SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task A_client_of_saml_cannot_use_oauth_and_one_of_oauth_cannot_use_saml()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var app = await SamlApp.CreateAsync(admin);

        var authorize = await admin.Get($"/connect/authorize?client_id={app.ClientId}&redirect_uri={Uri.EscapeDataString(app.Acs)}&response_type=code&scope=openid");
        Assert.DoesNotContain("code=", authorize.Headers.Location?.OriginalString ?? string.Empty, StringComparison.Ordinal);
        using var machine = fixture.Factory.CreateClient();
        Assert.False((await machine.PostForm("/connect/token", new() { ["grant_type"] = "client_credentials", ["client_id"] = app.ClientId })).IsSuccessStatusCode);

        // The settings without the client, as after a change of hands in the database.
        var client = (await fixture.Db.Clients.FindAsync(app.ClientId, Ct))!;
        client.ProtocolType = "oidc";
        await fixture.Db.Clients.SaveAsync(client, Ct);
        await SamlApp.AssertErrorPageAsync(await app.SignInAsync(admin), "not registered");
    }

    [Fact]
    public async Task The_private_key_of_the_certificate_is_encrypted_in_the_database()
    {
        using var browser = fixture.CreateBrowser();
        await SamlApp.CertificatesAsync(browser);

        var certificates = await fixture.Db.SamlCertificates.ListAsync(all => all, Ct);

        Assert.NotEmpty(certificates);
        Assert.All(certificates, c => Assert.ThrowsAny<CryptographicException>(() => X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(c.Pfx), null)));
    }

    private Task ChangeAsync(string userId, Action<IdPUser> change) => Features.TestData.ChangeUserAsync(fixture, userId, async (users, user) =>
    {
        change(user);
        Assert.True((await users.UpdateAsync(user)).Succeeded);
    });
}
