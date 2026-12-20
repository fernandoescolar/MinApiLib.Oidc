// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>The applications trust the claims of the tokens, so a user cannot write the ones that say who it is or what it may do.</summary>
public sealed class SelfAssignedClaimsTests(IdPFixture fixture)
{
    [Theory]
    [InlineData("department")]
    [InlineData("employeeNumber")]
    [InlineData("manager")]
    [InlineData("userType")]
    [InlineData("Role")]
    [InlineData("roles")]
    [InlineData("email")]
    [InlineData("email_verified")]
    [InlineData("preferred_username")]
    [InlineData("amr")]
    [InlineData("permission")]
    public async Task A_user_cannot_set_an_attribute_that_is_not_about_its_profile(string attribute)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;

        await browser.PutJson("/api/account/profile", new { attributes = new Dictionary<string, string> { [attribute] = "ceo", ["nickname"] = "Eve" } });

        var user = await Features.AccountTestData.FindUserAsync(fixture, id);
        Assert.Equal("Eve", user.Attributes["nickname"]);
        Assert.False(user.Attributes.ContainsKey(attribute));
    }

    [Fact]
    public async Task A_user_cannot_change_or_remove_what_its_organization_says_about_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{id}", new { attributes = new Dictionary<string, string> { ["department"] = "Support" } })).StatusCode);

        await browser.PutJson("/api/account/profile", new { attributes = new Dictionary<string, string> { ["department"] = "Finance" } });
        await browser.PutJson("/api/account/profile", new { attributes = new Dictionary<string, string> { ["department"] = "" } });

        Assert.Equal("Support", (await Features.AccountTestData.FindUserAsync(fixture, id)).Attributes["department"]);
    }

    [Fact]
    public async Task An_attribute_never_becomes_a_claim_of_the_protocol()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, userName) = await Features.TestData.SignedInUserAsync(fixture, admin);
        using var _ = browser;

        // As a user could have stored them before, or an application that writes in the database.
        await Features.TestData.ChangeUserAsync(fixture, id, async (users, user) =>
        {
            foreach (var claim in new[] { "role", "Role", "email", "email_verified", "preferred_username", "name", "sub", "groups", "amr", "idp" })
            {
                user.Attributes[claim] = "admin";
            }

            user.Attributes["nickname"] = "Eve";
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        });
        var tokens = await SecurityTestData.TokensAsync(fixture, admin, browser);
        using var client = SecurityTestData.Bearer(fixture, tokens.AccessToken);

        var userInfo = await client.GetJson("/connect/userinfo");

        Assert.Equal("Eve", userInfo.GetProperty("nickname").GetString());
        Assert.Equal(userName, userInfo.GetProperty("preferred_username").GetString());
        Assert.Equal(userName + "@example.com", userInfo.GetProperty("email").GetString());
        Assert.False(userInfo.GetProperty("email_verified").GetBoolean());
        Assert.False(userInfo.TryGetProperty("role", out var _));
        Assert.False(userInfo.TryGetProperty("groups", out var _));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.Get("/api/admin/users")).StatusCode);
    }
}
