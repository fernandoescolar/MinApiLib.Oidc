// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>Getting into the account of another through the external providers or the links of the e-mails.</summary>
public sealed class AccountTakeoverTests(IdPFixture fixture)
{
    private static KeyValuePair<string, string>[] Identity(string subject, string email, string? verified = null)
        => [new("sub", subject), new("email", email), .. verified == null ? Array.Empty<KeyValuePair<string, string>>() : [new("email_verified", verified)]];

    private static async Task<string> ProviderAsync(Features.IdentityProviders.IdentityProviderTestData providers, HttpClient admin, bool trustEmail)
    {
        var alias = await providers.CreateAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/identity-providers/{alias}", new { trustEmail })).StatusCode);
        return alias;
    }

    [Fact]
    public async Task Another_site_cannot_start_linking_an_account()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new Features.IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var (victim, _, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        var (attacker, _, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var v = victim;
        using var a = attacker;
        var ofTheAttacker = (await attacker.GetJson("/api/account/external")).EnumerateArray().Single(p => p.GetProperty("alias").GetString() == alias).GetProperty("linkUrl").GetString()!;

        // A link, an image or a redirect of a page of the attacker: without its token, or with the one of the attacker.
        var forged = await victim.Get($"/external/challenge?scheme={alias}&mode=link");
        var borrowed = await victim.Get(ofTheAttacker);

        Assert.StartsWith("/account/linked?error=", forged.Headers.Location?.ToString(), StringComparison.Ordinal);
        Assert.StartsWith("/account/linked?error=", borrowed.Headers.Location?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_external_account_does_not_take_the_address_of_another_as_its_user_name()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new Features.IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var victim = Features.TestData.NewName("victim");
        var victimId = await Features.TestData.CreateUserAsync(admin, victim);
        using var attacker = fixture.CreateBrowser();
        using var browser = fixture.CreateBrowser();

        await Features.SignIn.SignInTestData.CallbackAsync(attacker, Features.SignIn.SignInTestData.ExternalCookie(fixture, alias,
            [new("sub", Guid.NewGuid().ToString("N")), new("preferred_username", victim + "@example.com")]));
        await Browser.SignInAsync(browser, victim + "@example.com", Features.TestData.Password);

        Assert.NotEqual(victim + "@example.com", (await attacker.GetJson("/api/account/me")).GetProperty("userName").GetString());
        Assert.Equal(victimId, (await browser.GetJson("/api/account/me")).GetProperty("id").GetString());
    }

    [Fact]
    public async Task An_external_account_is_linked_only_in_the_session_that_asked()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new Features.IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var (other, _, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var o = other;
        using var anonymous = fixture.CreateBrowser();
        var userId = await Features.TestData.CreateUserAsync(admin, Features.TestData.NewName("victim"));

        foreach (var browser in new[] { other, anonymous })
        {
            await Features.SignIn.SignInTestData.CallbackAsync(browser,
                Features.SignIn.SignInTestData.ExternalCookie(fixture, alias, Identity(Guid.NewGuid().ToString("N"), "x@example.com"), mode: "link", linkTo: userId));
        }

        Assert.Empty((await Features.AccountTestData.FindUserAsync(fixture, userId)).Logins);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, "false")]
    public async Task An_external_account_is_not_linked_by_an_address_nobody_proved(bool confirmedHere, string? verifiedThere)
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new Features.IdentityProviders.IdentityProviderTestData(admin);
        var alias = await ProviderAsync(providers, admin, trustEmail: true);
        var userName = Features.TestData.NewName("victim");
        var userId = await Features.TestData.CreateUserAsync(admin, userName);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{userId}", new { emailConfirmed = confirmedHere })).StatusCode);
        using var browser = fixture.CreateBrowser();

        await Features.SignIn.SignInTestData.CallbackAsync(browser,
            Features.SignIn.SignInTestData.ExternalCookie(fixture, alias, Identity(Guid.NewGuid().ToString("N"), userName + "@example.com", verifiedThere)));

        Assert.Empty((await Features.AccountTestData.FindUserAsync(fixture, userId)).Logins);
        Assert.Null(await Features.SignIn.SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task A_provider_that_is_not_trusted_does_not_say_whose_an_address_is()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new Features.IdentityProviders.IdentityProviderTestData(admin);
        var alias = await ProviderAsync(providers, admin, trustEmail: false);
        var victim = Features.TestData.NewName("victim");
        await Features.TestData.CreateUserAsync(admin, victim);
        using var copy = fixture.CreateBrowser();
        using var fresh = fixture.CreateBrowser();
        var newcomer = Features.TestData.NewName("new") + "@example.com";

        await Features.SignIn.SignInTestData.CallbackAsync(copy,
            Features.SignIn.SignInTestData.ExternalCookie(fixture, alias, Identity(Guid.NewGuid().ToString("N"), victim + "@example.com", "true")));
        await Features.SignIn.SignInTestData.CallbackAsync(fresh,
            Features.SignIn.SignInTestData.ExternalCookie(fixture, alias, Identity(Guid.NewGuid().ToString("N"), newcomer, "true")));

        // No second account with the address of the victim, and no address an application would take as verified.
        Assert.Equal(1, await fixture.Db.Users.CountAsync(u => u.Email == victim + "@example.com", TestContext.Current.CancellationToken));
        Assert.Null(await Features.SignIn.SignInTestData.SessionUserAsync(copy));
        Assert.False((await fresh.GetJson("/api/account/me")).GetProperty("emailConfirmed").GetBoolean());
    }

    [Fact]
    public async Task An_external_account_does_not_skip_the_second_factor()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new Features.IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var (signedIn, id, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        var (sharedKey, _) = await Features.AccountTestData.EnableTotpAsync(signedIn);
        signedIn.Dispose();
        var subject = Guid.NewGuid().ToString("N");
        await Features.TestData.ChangeUserAsync(fixture, id, async (users, user) => Assert.True((await users.AddLoginAsync(user, new UserLoginInfo(alias, subject, "Corporate"))).Succeeded));
        using var browser = fixture.CreateBrowser();

        var callback = await Features.SignIn.SignInTestData.CallbackAsync(browser, Features.SignIn.SignInTestData.ExternalCookie(fixture, alias, Identity(subject, "x@example.com")));

        Assert.Equal("/login/mfa", callback.Headers.Location?.ToString());
        Assert.Null(await Features.SignIn.SignInTestData.SessionUserAsync(browser));

        await Features.AccountTestData.PostPageFormAsync(browser, "/login/mfa", "/login/mfa", new() { ["code"] = Features.Totp.Code(sharedKey) });
        var user = (await Features.SignIn.SignInTestData.SessionUserAsync(browser))!.Value;
        Assert.Equal(["external", "otp", "mfa"], Features.SignIn.SignInTestData.Amr(user));
        Assert.Equal(alias, user.GetProperty("idp").GetString());
    }

    [Fact]
    public async Task Who_registered_an_address_first_does_not_keep_the_account_of_its_owner()
    {
        using var admin = await Browser.AdminAsync(fixture);
        using var squatter = fixture.CreateBrowser();
        var name = Features.TestData.NewName("victim");
        Assert.Equal(HttpStatusCode.Redirect, (await Features.AccountTestData.PostPageFormAsync(squatter, "/register", "/register",
            new() { ["username"] = name, ["email"] = name + "@example.com", ["password"] = Features.TestData.Password })).StatusCode);
        var id = (await squatter.GetJson("/api/account/me")).GetProperty("id").GetString()!;
        await Features.TestData.AddPasskeyAsync(fixture, id, "Backdoor");
        await Features.TestData.AddLoginAsync(fixture, id, "corporate");

        // The owner of the address asks for a link, and follows it.
        var token = await Features.AccountTestData.TokenAsync(fixture, id, (users, user) => users.GeneratePasswordResetTokenAsync(user));
        using var owner = fixture.CreateBrowser();
        await Features.AccountTestData.PostPageFormAsync(owner, "/forgot-password", "/reset-password", new() { ["userId"] = id, ["token"] = token, ["password"] = "Owner-123456" });

        var user = await Features.AccountTestData.FindUserAsync(fixture, id);
        Assert.True(user.EmailConfirmed);
        Assert.Empty(user.Passkeys);
        Assert.Empty(user.Logins);
        Assert.Equal(HttpStatusCode.Unauthorized, (await squatter.Get("/api/account/me")).StatusCode);
    }

    [Theory]
    [InlineData("Host")]
    [InlineData("X-Forwarded-Host")]
    public async Task The_links_of_the_emails_do_not_go_where_the_request_says(string header)
    {
        var mail = new RecordingEmailSender();
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("IdP:Storage:Provider", "InMemory")
            .UseSetting("IdP:Issuer", "https://login.example.com")
            .ConfigureServices(services => services.AddSingleton<IdP.Infrastructure.Email.IEmailSender>(mail)));
        using var attacker = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var antiforgery = await Features.AccountTestData.AntiforgeryFieldAsync(attacker, "/forgot-password");
        attacker.DefaultRequestHeaders.TryAddWithoutValidation(header, "evil.example.com");

        Assert.Equal(HttpStatusCode.OK, (await attacker.PostForm("/forgot-password", new() { [antiforgery.Key] = antiforgery.Value, ["email"] = "admin@example.com" })).StatusCode);

        var text = await mail.NextAsync();
        Assert.Contains("https://login.example.com/reset-password?", text, StringComparison.Ordinal);
        Assert.DoesNotContain("evil", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Sending_emails_needs_the_public_address()
    {
        using var factory = fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("IdP:Storage:Provider", "InMemory")
            .UseSetting("IdP:Email:Smtp:Host", "smtp.example.com"));

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("IdP:Issuer", error.ToString(), StringComparison.Ordinal);
    }
}
