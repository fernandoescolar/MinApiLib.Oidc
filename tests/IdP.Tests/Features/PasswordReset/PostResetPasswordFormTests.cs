// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.PasswordReset;

public sealed class PostResetPasswordFormTests(IdPFixture fixture)
{
    private static Task<HttpResponseMessage> PostAsync(HttpClient browser, string userId, string token, string password)
        => AccountTestData.PostPageFormAsync(browser, "/forgot-password", "/reset-password", new Dictionary<string, string> { ["userId"] = userId, ["token"] = token, ["password"] = password });

    private Task<string> ResetTokenAsync(string userId) => AccountTestData.TokenAsync(fixture, userId, (users, user) => users.GeneratePasswordResetTokenAsync(user));

    private static Task<(string AppId, JsonElement Model)> PageAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Pages.ReadAsync(response);
    }

    [Fact]
    public async Task Changes_the_password_verifies_the_email_and_unlocks_the_account()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);
        await TestData.ChangeUserAsync(fixture, id, async (users, user) => Assert.True((await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddHours(1))).Succeeded));
        var token = await ResetTokenAsync(id);
        using var browser = fixture.CreateBrowser();

        var (appId, model) = await PageAsync(await PostAsync(browser, id, token, "Reset-123456"));

        Assert.Equal("message", appId);
        Assert.Equal("Password changed", model.GetProperty("title").GetString());
        Assert.True(await TestData.CanSignInAsync(fixture, userName, "Reset-123456"));
        var user = await AccountTestData.FindUserAsync(fixture, id);
        Assert.True(user.EmailConfirmed);
        Assert.Contains((await admin.GetJson($"/api/admin/users/{id}/events")).EnumerateArray(), e => e.GetProperty("name").GetString() == "Password reset");
    }

    [Fact]
    public async Task Shows_an_invalid_link_for_an_unknown_user()
    {
        using var browser = fixture.CreateBrowser();

        var (appId, model) = await PageAsync(await PostAsync(browser, "missing", "token", "Reset-123456"));

        Assert.Equal("message", appId);
        Assert.Equal("Invalid link", model.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Asks_again_when_there_is_no_password()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        using var browser = fixture.CreateBrowser();

        var (appId, model) = await PageAsync(await PostAsync(browser, id, "token", string.Empty));

        Assert.Equal("reset-password", appId);
        Assert.Equal("Type the new password.", model.GetProperty("error").GetString());
        Assert.Equal("token", model.GetProperty("token").GetString());
    }

    [Fact]
    public async Task Shows_an_expired_link_for_a_token_that_is_not_valid()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);
        var token = await ResetTokenAsync(id);
        using var browser = fixture.CreateBrowser();
        Assert.Equal("Password changed", (await PageAsync(await PostAsync(browser, id, token, "Reset-123456"))).Model.GetProperty("title").GetString());

        // A token is good once: the password change renews the security stamp.
        var (appId, model) = await PageAsync(await PostAsync(browser, id, token, "Again-123456"));

        Assert.Equal("message", appId);
        Assert.Equal("Link expired", model.GetProperty("title").GetString());
        Assert.True(await TestData.CanSignInAsync(fixture, userName, "Reset-123456"));
    }

    [Fact]
    public async Task Asks_again_when_the_new_password_is_too_weak()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);
        var token = await ResetTokenAsync(id);
        using var browser = fixture.CreateBrowser();

        var (appId, model) = await PageAsync(await PostAsync(browser, id, token, "abc"));

        Assert.Equal("reset-password", appId);
        Assert.False(string.IsNullOrEmpty(model.GetProperty("error").GetString()));
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }
}
