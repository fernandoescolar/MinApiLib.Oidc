// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>Guessing passwords and codes, and what the answers tell about the accounts.</summary>
public sealed class SignInAttackTests(IdPFixture fixture)
{
    private static Task<HttpResponseMessage> PostCodeAsync(HttpClient browser, string code)
        => Features.AccountTestData.PostPageFormAsync(browser, "/login/mfa", "/login/mfa", new() { ["code"] = code });

    private static string Wrong(string sharedKey, int offset = 500_000)
        => ((int.Parse(Features.Totp.Code(sharedKey), System.Globalization.CultureInfo.InvariantCulture) + offset) % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<string?> ErrorAsync(HttpResponseMessage page) => (await Pages.ReadAsync(page)).Model.GetProperty("error").GetString();

    [Fact]
    public async Task Knowing_the_password_gives_no_more_guesses_of_the_second_factor()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, userName, sharedKey, _) = await Features.AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;

        // Signs in again before the fifth failure, to start the count again.
        for (var i = 1; i <= 6; i++)
        {
            using var attacker = fixture.CreateBrowser();
            var login = await Browser.SignInAsync(attacker, userName, Features.TestData.Password);
            if (login.Headers.Location?.ToString() == "/login/mfa")
            {
                await PostCodeAsync(attacker, Wrong(sharedKey, i));
            }
        }

        Assert.NotNull((await Features.AccountTestData.FindUserAsync(fixture, id)).LockoutEnd);
    }

    [Fact]
    public async Task A_locked_account_does_not_take_even_the_right_code()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _, sharedKey, _) = await Features.AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;
        var antiforgery = await Features.AccountTestData.AntiforgeryFieldAsync(browser, "/login/mfa");
        await Features.TestData.ChangeUserAsync(fixture, id, async (users, user) => Assert.True((await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(5))).Succeeded));

        // The attacker keeps the cookie and the token of the page, and goes on guessing.
        await browser.PostForm("/login/mfa", new() { [antiforgery.Key] = antiforgery.Value, ["code"] = Features.Totp.Code(sharedKey) });

        Assert.Equal(HttpStatusCode.Redirect, (await browser.Get("/account")).StatusCode);
        await Features.TestData.ChangeUserAsync(fixture, id, async (users, user) => Assert.True((await users.SetLockoutEndDateAsync(user, null)).Succeeded));
        Assert.Equal(HttpStatusCode.Redirect, (await browser.Get("/account")).StatusCode);
    }

    [Fact]
    public async Task The_second_step_ends_when_the_password_changes_or_the_account_is_disabled()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (changed, changedId, _, changedKey, _) = await Features.AccountTestData.PendingMfaAsync(fixture, admin);
        var (disabled, disabledId, _, disabledKey, _) = await Features.AccountTestData.PendingMfaAsync(fixture, admin);
        using var a = changed;
        using var b = disabled;
        var changedField = await Features.AccountTestData.AntiforgeryFieldAsync(changed, "/login/mfa");
        var disabledField = await Features.AccountTestData.AntiforgeryFieldAsync(disabled, "/login/mfa");

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutJson($"/api/admin/users/{changedId}/password", new { password = "Another-123456" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{disabledId}", new { enabled = false })).StatusCode);

        await changed.PostForm("/login/mfa", new() { [changedField.Key] = changedField.Value, ["code"] = Features.Totp.Code(changedKey) });
        await disabled.PostForm("/login/mfa", new() { [disabledField.Key] = disabledField.Value, ["code"] = Features.Totp.Code(disabledKey) });

        Assert.Equal(HttpStatusCode.Redirect, (await changed.Get("/account")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await disabled.Get("/account")).StatusCode);
    }

    [Fact]
    public async Task A_code_of_the_authenticator_works_once()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, _, userName, sharedKey, _) = await Features.AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;
        using var attacker = fixture.CreateBrowser();
        await Browser.SignInAsync(attacker, userName, Features.TestData.Password);
        var code = Features.Totp.Code(sharedKey);

        Assert.Equal(HttpStatusCode.Redirect, (await PostCodeAsync(browser, code)).StatusCode);

        // Seen over the shoulder, or given to a phishing page.
        Assert.Equal(HttpStatusCode.OK, (await PostCodeAsync(attacker, code)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await attacker.Get("/account")).StatusCode);
    }

    private static Task<HttpResponseMessage> GuessAsync(HttpClient browser, KeyValuePair<string, string> antiforgery, string userName, string password)
        => browser.PostForm("/login", new() { [antiforgery.Key] = antiforgery.Value, ["username"] = userName, ["password"] = password });

    [Fact]
    public async Task Guessing_at_the_same_time_gives_no_more_guesses()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = Features.TestData.NewName("user");
        var id = await Features.TestData.CreateUserAsync(admin, userName);
        using var attacker = fixture.CreateBrowser();
        var antiforgery = await Features.AccountTestData.AntiforgeryFieldAsync(attacker, "/login");

        var guesses = Enumerable.Range(0, 20).Select(i => GuessAsync(attacker, antiforgery, userName, "Guess-" + i)).ToList();
        await Task.WhenAll(guesses);

        Assert.NotNull((await Features.AccountTestData.FindUserAsync(fixture, id)).LockoutEnd);
        Assert.Equal(HttpStatusCode.OK, (await GuessAsync(attacker, antiforgery, userName, Features.TestData.Password)).StatusCode);
    }

    [Fact]
    public async Task The_current_password_cannot_be_guessed_from_a_stolen_session()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;

        for (var i = 0; i < 5; i++)
        {
            await browser.PostJson("/api/account/password", new { currentPassword = "Guess-" + i, newPassword = "Another-123456" });
        }

        Assert.NotNull((await Features.AccountTestData.FindUserAsync(fixture, id)).LockoutEnd);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostJson("/api/account/password", new { currentPassword = Features.TestData.Password, newPassword = "Another-123456" })).StatusCode);
    }

    [Fact]
    public async Task The_answer_does_not_tell_which_accounts_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (wrong, locked, disabled) = (Features.TestData.NewName("wrong"), Features.TestData.NewName("locked"), Features.TestData.NewName("disabled"));
        await Features.TestData.CreateUserAsync(admin, wrong);
        var lockedId = await Features.TestData.CreateUserAsync(admin, locked);
        var disabledId = await Features.TestData.CreateUserAsync(admin, disabled);
        await Features.TestData.ChangeUserAsync(fixture, lockedId, async (users, user) => Assert.True((await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(5))).Succeeded));
        await admin.PutJson($"/api/admin/users/{disabledId}", new { enabled = false });
        using var attacker = fixture.CreateBrowser();

        var answers = new List<string?>();
        foreach (var name in new[] { Features.TestData.NewName("nobody"), wrong, locked, disabled })
        {
            answers.Add(await ErrorAsync(await Browser.SignInAsync(attacker, name, "Wrong-123456")));
        }

        Assert.Single(answers.Distinct());
    }

    [Theory]
    [InlineData("https://evil.example.com")]
    [InlineData("//evil.example.com")]
    [InlineData("/\\evil.example.com")]
    [InlineData("/\t/evil.example.com")]
    [InlineData("/\n/evil.example.com")]
    [InlineData("\t//evil.example.com")]
    [InlineData("javascript:alert(1)")]
    public async Task Signing_in_does_not_send_the_browser_to_another_site(string returnUrl)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = Features.TestData.NewName("user");
        await Features.TestData.CreateUserAsync(admin, userName);
        using var browser = fixture.CreateBrowser();
        var antiforgery = await Features.AccountTestData.AntiforgeryFieldAsync(browser, "/login");

        var response = await browser.PostForm("/login", new() { [antiforgery.Key] = antiforgery.Value, ["username"] = userName, ["password"] = Features.TestData.Password, ["returnUrl"] = returnUrl });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account", response.Headers.Location?.ToString());
    }
}
