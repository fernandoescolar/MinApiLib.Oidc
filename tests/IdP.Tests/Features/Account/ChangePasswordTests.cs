// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class ChangePasswordTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_new_password_signs_in()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostJson("/api/account/password", new { currentPassword = TestData.Password, newPassword = "Other-654321" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(await TestData.CanSignInAsync(fixture, userName, "Other-654321"));
        Assert.False(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
        Assert.Equal(HttpStatusCode.OK, (await browser.Get("/api/account/me")).StatusCode);
    }

    [Fact]
    public async Task Gives_a_first_password_without_asking_for_the_current_one()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await AccountTestData.RemovePasswordAsync(fixture, id);

        var response = await browser.PostJson("/api/account/password", new { newPassword = "First-123456" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(await TestData.CanSignInAsync(fixture, userName, "First-123456"));
    }

    [Fact]
    public async Task Returns_400_when_there_is_no_new_password()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostJson("/api/account/password", new { currentPassword = TestData.Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.NewPassword", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_current_password_is_missing()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostJson("/api/account/password", new { newPassword = "Other-654321" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("currentPassword", out _));
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    [Fact]
    public async Task Returns_400_when_the_current_password_is_wrong()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostJson("/api/account/password", new { currentPassword = "Wrong-123456", newPassword = "Other-654321" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("PasswordMismatch", out _));
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    [Fact]
    public async Task Returns_400_when_the_new_password_is_too_weak()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PostJson("/api/account/password", new { currentPassword = TestData.Password, newPassword = "abc" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("PasswordTooShort", out _));
    }
}