// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class UpdateProfileTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_profile_changed()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.PutJson("/api/account/profile", new
        {
            firstName = " Ada ",
            lastName = "Lovelace",
            phoneNumber = " +34 600 000 000 ",
            email = userName + "@example.com",
            attributes = new Dictionary<string, string> { ["nickname"] = " Countess ", ["department"] = "Board", ["role"] = "admin" }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.False(body.GetProperty("emailChangePending").GetBoolean());
        var profile = body.GetProperty("profile");
        Assert.Equal("Ada", profile.GetProperty("firstName").GetString());
        Assert.Equal("Lovelace", profile.GetProperty("lastName").GetString());
        Assert.Equal("+34 600 000 000", profile.GetProperty("phoneNumber").GetString());
        Assert.Equal("Countess", profile.GetProperty("attributes").GetProperty("nickname").GetString());
        // What the applications decide with is not the user's to set.
        Assert.False(profile.GetProperty("attributes").TryGetProperty("department", out _));
        Assert.False(profile.GetProperty("attributes").TryGetProperty("role", out _));
        Assert.Empty(profile.GetProperty("roles").EnumerateArray());
    }

    [Fact]
    public async Task Removes_the_attributes_given_empty()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        await browser.PutJson("/api/account/profile", new { attributes = new Dictionary<string, string> { ["nickname"] = "Ada" } });

        var response = await browser.PutJson("/api/account/profile", new { attributes = new Dictionary<string, string> { ["nickname"] = " " } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False((await response.Json()).GetProperty("profile").GetProperty("attributes").TryGetProperty("nickname", out _));
    }

    [Fact]
    public async Task Keeps_a_new_email_pending_until_it_is_verified()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var newEmail = TestData.NewName("new") + "@example.com";

        var response = await browser.PutJson("/api/account/profile", new { email = newEmail });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.True(body.GetProperty("emailChangePending").GetBoolean());
        Assert.Equal(newEmail, body.GetProperty("pendingEmail").GetString());
        Assert.Equal(userName + "@example.com", body.GetProperty("profile").GetProperty("email").GetString());
    }

    [Fact]
    public async Task Returns_400_and_changes_nothing_when_another_account_uses_the_email()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var other = TestData.NewName("other");
        await TestData.CreateUserAsync(admin, other);

        var response = await browser.PutJson("/api/account/profile", new { firstName = "Changed", email = other + "@example.com" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("email", out _));
        Assert.Null((await AccountTestData.FindUserAsync(fixture, id)).FirstName);
    }
}