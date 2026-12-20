// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Registration;

public sealed class GetVerifyEmailPageTests(IdPFixture fixture)
{
    private static string Path(string userId, string token, string? email = null, string? returnUrl = null)
        => $"/verify-email?userId={userId}&token={Uri.EscapeDataString(token)}"
            + (email == null ? string.Empty : "&email=" + Uri.EscapeDataString(email))
            + (returnUrl == null ? string.Empty : "&returnUrl=" + Uri.EscapeDataString(returnUrl));

    private static async Task<JsonElement> MessageAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (appId, model) = await Pages.ReadAsync(response);
        Assert.Equal("message", appId);
        return model;
    }

    [Fact]
    public async Task Verifies_the_email_and_offers_to_sign_in()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);
        var token = await AccountTestData.TokenAsync(fixture, id, (users, user) => users.GenerateEmailConfirmationTokenAsync(user));
        using var browser = fixture.CreateBrowser();

        var model = await MessageAsync(await browser.Get(Path(id, token, returnUrl: "/account/security")));

        Assert.Equal("E-mail verified", model.GetProperty("title").GetString());
        Assert.Equal("/login?returnUrl=%2Faccount%2Fsecurity", model.GetProperty("linkHref").GetString());
        Assert.True((await AccountTestData.FindUserAsync(fixture, id)).EmailConfirmed);
        Assert.Contains((await admin.GetJson($"/api/admin/users/{id}/events")).EnumerateArray(), e => e.GetProperty("name").GetString() == "E-mail verified");
    }

    [Fact]
    public async Task Changes_the_email_and_keeps_the_session_of_the_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var newEmail = TestData.NewName("new") + "@example.com";
        var token = await AccountTestData.TokenAsync(fixture, id, (users, user) => users.GenerateChangeEmailTokenAsync(user, newEmail));

        var model = await MessageAsync(await browser.Get(Path(id, token, newEmail)));

        Assert.Equal("E-mail verified", model.GetProperty("title").GetString());
        Assert.Equal("/account", model.GetProperty("linkHref").GetString());
        var me = await browser.GetJson("/api/account/me");
        Assert.Equal(newEmail, me.GetProperty("email").GetString());
        Assert.True(me.GetProperty("emailConfirmed").GetBoolean());
    }

    [Fact]
    public async Task Shows_an_invalid_link_for_a_token_that_is_not_valid()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        using var browser = fixture.CreateBrowser();

        var model = await MessageAsync(await browser.Get(Path(id, "not-a-token")));

        Assert.Equal("Invalid link", model.GetProperty("title").GetString());
        Assert.Contains("expired", model.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.False((await AccountTestData.FindUserAsync(fixture, id)).EmailConfirmed);
    }

    [Theory]
    [InlineData("/verify-email")]
    [InlineData("/verify-email?userId=missing&token=t")]
    public async Task Shows_an_invalid_link_without_a_known_user_and_a_token(string path)
    {
        using var browser = fixture.CreateBrowser();

        var model = await MessageAsync(await browser.Get(path));

        Assert.Equal("Invalid link", model.GetProperty("title").GetString());
        Assert.Equal("This verification link is not valid.", model.GetProperty("text").GetString());
    }
}
