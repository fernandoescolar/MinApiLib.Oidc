// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class RegisterPasskeyTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_passkey_and_it_signs_in()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        using var authenticator = new FakeAuthenticator();

        var response = await AccountTestData.RegisterPasskeyAsync(browser, authenticator, "  Laptop  ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var passkey = await response.Json();
        Assert.Equal(authenticator.Id, passkey.GetProperty("id").GetString());
        Assert.Equal("Laptop", passkey.GetProperty("name").GetString());
        var me = await browser.GetJson("/api/account/me");
        Assert.Single(me.GetProperty("passkeys").EnumerateArray(), p => p.GetProperty("id").GetString() == authenticator.Id);
    }

    [Fact]
    public async Task Names_the_passkey_by_its_date_when_no_name_is_given()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        using var authenticator = new FakeAuthenticator();

        var response = await AccountTestData.RegisterPasskeyAsync(browser, authenticator);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("Passkey of ", (await response.Json()).GetProperty("name").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_400_when_there_is_no_credential()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostRawJson("/api/account/passkeys", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.Credential", out _));
    }

    [Fact]
    public async Task Returns_400_when_no_options_were_asked_for()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        using var authenticator = new FakeAuthenticator();
        var options = await (await browser.PostRawJson("/api/account/passkeys/options", "{}")).Text();
        var credential = authenticator.Create(options);
        // The first attempt takes the state of the ceremony: the second one has none.
        await browser.PostJson("/api/account/passkeys", new { credential });

        var response = await browser.PostJson("/api/account/passkeys", new { credential });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("expired", await response.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_400_when_the_credential_is_not_accepted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        Assert.Equal(HttpStatusCode.OK, (await browser.PostRawJson("/api/account/passkeys/options", "{}")).StatusCode);

        var response = await browser.PostJson("/api/account/passkeys", new { credential = """{"id":"AAAA","rawId":"AAAA","type":"public-key","response":{}}""" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("not accepted", await response.Text(), StringComparison.Ordinal);
        Assert.Empty((await browser.GetJson("/api/account/me")).GetProperty("passkeys").EnumerateArray());
    }
}