// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class PostMfaFormTests(IdPFixture fixture)
{
    private static Task<HttpResponseMessage> PostAsync(HttpClient browser, string code, bool recovery = false)
        => AccountTestData.PostPageFormAsync(browser, "/login/mfa", "/login/mfa", new Dictionary<string, string> { ["code"] = code, ["recovery"] = recovery ? "true" : "false" });

    private static string WrongCode(string sharedKey)
        => ((int.Parse(Totp.Code(sharedKey), System.Globalization.CultureInfo.InvariantCulture) + 500_000) % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public async Task Signs_in_with_the_code_of_the_authenticator()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, _, _, sharedKey, _) = await AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;
        var code = Totp.Code(sharedKey);

        var response = await PostAsync(browser, code[..3] + "-" + code[3..]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account", response.Headers.Location?.ToString());
        Assert.Equal(["pwd", "otp", "mfa"], SignInTestData.Amr((await SignInTestData.SessionUserAsync(browser))!.Value));
    }

    [Fact]
    public async Task Signs_in_with_a_recovery_code_once()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, _, _, _, codes) = await AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;

        var response = await PostAsync(browser, codes[0], recovery: true);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(9, (await browser.GetJson("/api/account/me")).GetProperty("recoveryCodesLeft").GetInt32());
    }

    [Fact]
    public async Task Shows_an_error_for_a_wrong_code()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, _, _, sharedKey, _) = await AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;

        var wrongCode = await PostAsync(browser, WrongCode(sharedKey));
        var wrongRecovery = await PostAsync(browser, "not-a-code", recovery: true);

        Assert.Equal(HttpStatusCode.OK, wrongCode.StatusCode);
        Assert.StartsWith("That code is not valid.", (await Pages.ReadAsync(wrongCode)).Model.GetProperty("error").GetString(), StringComparison.Ordinal);
        Assert.Equal("That recovery code is not valid.", (await Pages.ReadAsync(wrongRecovery)).Model.GetProperty("error").GetString());
        Assert.Null(await SignInTestData.SessionUserAsync(browser));
    }

    [Fact]
    public async Task Locks_the_account_after_too_many_wrong_codes()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _, sharedKey, _) = await AccountTestData.PendingMfaAsync(fixture, admin);
        using var _ = browser;
        HttpResponseMessage response;
        var attempts = 0;
        do
        {
            response = await PostAsync(browser, WrongCode(sharedKey));
        }
        while (response.StatusCode == HttpStatusCode.OK && ++attempts < 10);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/login?error=", response.Headers.Location?.ToString(), StringComparison.Ordinal);
        Assert.Equal(4, attempts);
        Assert.NotNull((await AccountTestData.FindUserAsync(fixture, id)).LockoutEnd);
        Assert.Equal("/login", (await browser.Get("/login/mfa")).Headers.Location?.ToString());
    }

    [Fact]
    public async Task Redirects_to_the_login_page_without_a_pending_sign_in()
    {
        using var browser = fixture.CreateBrowser();
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, "/login");

        var response = await browser.PostForm("/login/mfa", new Dictionary<string, string> { [antiforgery.Key] = antiforgery.Value, ["code"] = "123456" });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", response.Headers.Location?.ToString());
    }
}
