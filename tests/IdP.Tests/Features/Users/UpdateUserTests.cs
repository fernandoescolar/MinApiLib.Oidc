// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class UpdateUserTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_and_changes_only_what_is_given()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);

        var response = await admin.PutJson($"/api/admin/users/{id}", new { firstName = "Grace", roles = new[] { "admin" } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Json();
        Assert.Equal("Grace", user.GetProperty("firstName").GetString());
        Assert.Equal(userName, user.GetProperty("userName").GetString());
        Assert.Equal(userName + "@example.com", user.GetProperty("email").GetString());
        Assert.Equal(["admin"], user.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
    }

    [Fact]
    public async Task Renames_the_user_and_changes_its_email()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);
        await admin.PostRawJson($"/api/admin/users/{id}/actions/confirm-email", "{}");

        var response = await admin.PutJson($"/api/admin/users/{id}", new { userName = userName + "-renamed", email = "renamed-" + userName + "@example.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Json();
        Assert.Equal(userName + "-renamed", user.GetProperty("userName").GetString());
        Assert.Equal("renamed-" + userName + "@example.com", user.GetProperty("email").GetString());
        Assert.False(user.GetProperty("emailConfirmed").GetBoolean());
        Assert.True(await TestData.CanSignInAsync(fixture, userName + "-renamed", TestData.Password));
        Assert.False(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    [Fact]
    public async Task Disabling_the_user_ends_its_sessions()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var user = browser;

        var response = await admin.PutJson($"/api/admin/users/{id}", new { enabled = false });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Get("/api/account/me")).StatusCode);
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutJson("/api/admin/users/missing", new { firstName = "Nobody" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_a_role_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));

        var response = await admin.PutJson($"/api/admin/users/{id}", new { roles = new[] { "no-such-role" } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_and_changes_nothing_when_the_new_name_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var taken = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, taken);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);

        var response = await admin.PutJson($"/api/admin/users/{id}", new { userName = taken, firstName = "Changed", email = "changed-" + userName + "@example.com" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("DuplicateUserName", out _));
        var user = await admin.GetJson($"/api/admin/users/{id}");
        Assert.Equal(userName, user.GetProperty("userName").GetString());
        Assert.Equal(userName + "@example.com", user.GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, user.GetProperty("firstName").ValueKind);
    }

    [Fact]
    public async Task Returns_400_when_administrators_remove_their_own_admin_role()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var me = await admin.GetJson("/api/account/me");

        var response = await admin.PutJson($"/api/admin/users/{me.GetProperty("id").GetString()}", new { roles = Array.Empty<string>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("roles", out _));
    }
}
