// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>Changing a credential because somebody else may have it ends what they got with it.</summary>
public sealed class SessionRevocationTests(IdPFixture fixture)
{
    [Theory]
    [InlineData("change")]
    [InlineData("reset")]
    [InlineData("admin")]
    [InlineData("scim")]
    [InlineData("disable")]
    public async Task The_sessions_and_the_tokens_end_with_the_password(string how)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (thief, id, userName) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var t = thief;
        using var owner = fixture.CreateBrowser();
        await Browser.SignInAsync(owner, userName, Features.TestData.Password);
        await Browser.AddAntiforgeryHeaderAsync(owner, "/account");
        var tokens = await SecurityTestData.TokensAsync(fixture, admin, thief);
        const string Password = "Another-123456";

        var response = how switch
        {
            "change" => await owner.PostJson("/api/account/password", new { currentPassword = Features.TestData.Password, newPassword = Password }),
            "reset" => await Features.AccountTestData.PostPageFormAsync(owner, "/forgot-password", "/reset-password", new()
            {
                ["userId"] = id, ["token"] = await Features.AccountTestData.TokenAsync(fixture, id, (users, user) => users.GeneratePasswordResetTokenAsync(user)), ["password"] = Password
            }),
            "admin" => await admin.PutJson($"/api/admin/users/{id}/password", new { password = Password }),
            "scim" => await (await SecurityTestData.ScimAsync(fixture, admin)).PatchScim($"/scim/v2/Users/{id}", new
            {
                schemas = new[] { "urn:ietf:params:scim:api:messages:2.0:PatchOp" }, Operations = new[] { new { op = "replace", path = "password", value = Password } }
            }),
            _ => await admin.PutJson($"/api/admin/users/{id}", new { enabled = false })
        };
        Assert.True(response.IsSuccessStatusCode, await response.Text());
        if (how == "disable")
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{id}", new { enabled = true })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await thief.Get("/api/account/me")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SecurityTestData.RefreshAsync(fixture, tokens)).StatusCode);
        if (how == "change")
        {
            Assert.Equal(HttpStatusCode.OK, (await owner.Get("/api/account/me")).StatusCode);
        }
    }

    [Fact]
    public async Task A_stolen_session_cannot_replace_the_second_factor()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;
        await Features.AccountTestData.EnableTotpAsync(browser);
        var key = (await Features.AccountTestData.FindUserAsync(fixture, id)).AuthenticatorKey;

        var response = await browser.PostJson("/api/account/totp/setup", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(key, (await Features.AccountTestData.FindUserAsync(fixture, id)).AuthenticatorKey);
    }

    [Theory]
    [InlineData("POST", "/api/admin/keys/rotate")]
    [InlineData("DELETE", "/api/admin/keys/x")]
    public async Task An_old_session_of_an_administrator_signs_in_again_to_change_the_signing_keys(string method, string path)
    {
        using var admin = await Browser.AdminAsync(fixture);
        using var old = OldSession.From(fixture, await OldSession.UserAsync(admin), TimeSpan.FromHours(1));
        await Browser.AddAntiforgeryHeaderAsync(old, "/admin");

        Assert.Equal(HttpStatusCode.OK, (await old.Get("/api/admin/keys")).StatusCode);
        var response = await SecurityTestData.SendAsync(old, method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("recent_sign_in_required", (await response.Json()).GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("POST", "/api/account/totp/setup")]
    [InlineData("POST", "/api/account/totp/enable")]
    [InlineData("DELETE", "/api/account/totp")]
    [InlineData("POST", "/api/account/recovery-codes")]
    [InlineData("POST", "/api/account/passkeys/options")]
    [InlineData("POST", "/api/account/passkeys")]
    [InlineData("DELETE", "/api/account/passkeys/x")]
    [InlineData("POST", "/api/account/password")]
    [InlineData("DELETE", "/api/account/external/x")]
    public async Task An_old_session_signs_in_again_to_change_how_the_user_signs_in(string method, string path)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, _, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;
        using var old = OldSession.From(fixture, await OldSession.UserAsync(browser), TimeSpan.FromHours(1));
        await Browser.AddAntiforgeryHeaderAsync(old, "/account");

        Assert.Equal(HttpStatusCode.OK, (await old.Get("/api/account/me")).StatusCode);
        var response = await SecurityTestData.SendAsync(old, method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("recent_sign_in_required", (await response.Json()).GetProperty("code").GetString());

        // And the login page asks again, instead of sending back who is signed in.
        Assert.Equal(HttpStatusCode.OK, (await old.Get("/login?returnUrl=%2Faccount&prompt=login")).StatusCode);
    }
}
