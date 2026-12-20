// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class GetExternalCallbackTests(IdPFixture fixture)
{
    private static KeyValuePair<string, string>[] Claims(string subject, string? email = null, params KeyValuePair<string, string>[] more)
        => [new("sub", subject), .. email == null ? [] : new KeyValuePair<string, string>[] { new("email", email) }, .. more];

    private Task LinkAsync(string userId, string alias, string subject)
        => TestData.ChangeUserAsync(fixture, userId, async (users, user) => Assert.True((await users.AddLoginAsync(user, new UserLoginInfo(alias, subject, "Corporate"))).Succeeded));

    [Fact]
    public async Task Signs_in_the_user_linked_to_the_external_account()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var userName = TestData.NewName("user");
        var userId = await TestData.CreateUserAsync(admin, userName);
        var subject = Guid.NewGuid().ToString("N");
        await LinkAsync(userId, alias, subject);
        using var browser = fixture.CreateBrowser();

        var response = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias, Claims(subject), returnUrl: "/account/security"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account/security", response.Headers.Location?.ToString());
        var user = await SignInTestData.SessionUserAsync(browser);
        Assert.NotNull(user);
        Assert.Equal(userName, user.Value.GetProperty("userName").GetString());
        Assert.Equal(alias, user.Value.GetProperty("idp").GetString());
        Assert.Equal(["external"], SignInTestData.Amr(user.Value));
    }

    [Fact]
    public async Task Redirects_to_the_login_page_without_the_cookie_of_the_provider()
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get("/external/callback");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?error=" + Uri.EscapeDataString("The external sign-in failed."), response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Redirects_to_the_login_page_when_the_provider_gave_no_subject_or_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        using var browser = fixture.CreateBrowser();
        using var other = fixture.CreateBrowser();

        var noSubject = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias, [new("email", "x@example.com")]));
        var gone = await SignInTestData.CallbackAsync(other, SignInTestData.ExternalCookie(fixture, "missing-provider", Claims("123")));

        var expected = "/login?error=" + Uri.EscapeDataString("The external provider did not identify the user.");
        Assert.Equal(expected, noSubject.Headers.Location?.ToString());
        Assert.Equal(expected, gone.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Redirects_to_the_login_page_when_no_account_is_linked_and_none_is_provisioned()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/identity-providers/{alias}", new { autoProvision = false })).StatusCode);
        using var browser = fixture.CreateBrowser();

        var response = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias, Claims(Guid.NewGuid().ToString("N"))));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/login?error=" + Uri.EscapeDataString("No account is linked"), response.Headers.Location?.ToString(), StringComparison.Ordinal);
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Provisions_a_user_from_the_claims_of_the_provider_by_default()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/identity-providers/{alias}", new { trustEmail = true })).StatusCode);
        var preferred = TestData.NewName("ext");
        using var browser = fixture.CreateBrowser();

        var response = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias,
            Claims(Guid.NewGuid().ToString("N"), preferred + "@example.com", new("preferred_username", preferred + " !"), new("given_name", "Grace"), new("family_name", "Hopper"))));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var me = await browser.GetJson("/api/account/me");
        Assert.Equal(preferred, me.GetProperty("userName").GetString());
        Assert.Equal("Grace", me.GetProperty("firstName").GetString());
        Assert.Equal("Hopper", me.GetProperty("lastName").GetString());
        Assert.True(me.GetProperty("emailConfirmed").GetBoolean());
        Assert.False(me.GetProperty("hasPassword").GetBoolean());
        Assert.Equal(alias, Assert.Single(me.GetProperty("logins").EnumerateArray()).GetProperty("provider").GetString());
    }

    [Fact]
    public async Task Links_the_user_with_the_same_email_when_the_provider_is_trusted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/identity-providers/{alias}", new { trustEmail = true, autoProvision = false })).StatusCode);
        var userName = TestData.NewName("user");
        var userId = await TestData.CreateUserAsync(admin, userName);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{userId}", new { emailConfirmed = true })).StatusCode);
        using var browser = fixture.CreateBrowser();

        var response = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias, Claims(Guid.NewGuid().ToString("N"), userName + "@example.com")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(userId, (await browser.GetJson("/api/account/me")).GetProperty("id").GetString());
        Assert.Single((await AccountTestData.FindUserAsync(fixture, userId)).Logins, l => l.LoginProvider == alias);
    }

    [Fact]
    public async Task Redirects_to_the_login_page_when_the_user_is_disabled()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var userId = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        var subject = Guid.NewGuid().ToString("N");
        await LinkAsync(userId, alias, subject);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{userId}", new { enabled = false })).StatusCode);
        using var browser = fixture.CreateBrowser();

        var response = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias, Claims(subject)));

        Assert.Equal("/login?error=" + Uri.EscapeDataString("This account cannot sign in right now."), response.Headers.Location?.ToString());
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Links_the_external_account_to_the_user_who_asked()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var (signedIn, userId, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var subject = Guid.NewGuid().ToString("N");

        var response = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias, Claims(subject), mode: "link", linkTo: userId, returnUrl: "https://evil.example.com"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account/linked", response.Headers.Location?.ToString());
        var login = Assert.Single((await AccountTestData.FindUserAsync(fixture, userId)).Logins);
        Assert.Equal(alias, login.LoginProvider);
        Assert.Equal(subject, login.ProviderKey);
    }

    [Fact]
    public async Task Refuses_to_link_an_external_account_linked_to_another_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var ownerId = await TestData.CreateUserAsync(admin, TestData.NewName("owner"));
        var (signedIn, userId, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var subject = Guid.NewGuid().ToString("N");
        await LinkAsync(ownerId, alias, subject);

        var response = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias, Claims(subject), mode: "link", linkTo: userId));

        Assert.Equal("/account/linked?error=taken", response.Headers.Location?.ToString());
        Assert.Empty((await AccountTestData.FindUserAsync(fixture, userId)).Logins);
    }

    [Fact]
    public async Task Redirects_to_the_login_page_when_the_user_to_link_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        using var browser = fixture.CreateBrowser();

        var response = await SignInTestData.CallbackAsync(browser, SignInTestData.ExternalCookie(fixture, alias, Claims("123"), mode: "link", linkTo: "missing", returnUrl: "/account/linked"));

        Assert.Equal("/login?returnUrl=%2Faccount%2Flinked", response.Headers.Location?.ToString());
    }
}
