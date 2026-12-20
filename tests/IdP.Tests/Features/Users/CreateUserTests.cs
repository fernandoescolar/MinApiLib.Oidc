// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class CreateUserTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_a_location_that_resolves()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");

        var response = await admin.PostJson("/api/admin/users", new
        {
            userName = $" {userName} ",
            email = userName + "@example.com",
            emailConfirmed = true,
            firstName = " Ada ",
            lastName = "Lovelace",
            password = TestData.Password,
            roles = new[] { "admin" },
            attributes = new { team = "core" }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.Json();
        Assert.Equal(userName, user.GetProperty("userName").GetString());
        Assert.Equal("Ada", user.GetProperty("firstName").GetString());
        Assert.True(user.GetProperty("emailConfirmed").GetBoolean());
        Assert.True(user.GetProperty("enabled").GetBoolean());
        Assert.True(user.GetProperty("hasPassword").GetBoolean());
        Assert.Equal(["admin"], user.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
        Assert.Equal("core", user.GetProperty("attributes").GetProperty("team").GetString());

        Assert.NotNull(response.Headers.Location);
        var get = await admin.Get(response.Headers.Location.PathAndQuery);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(user.GetProperty("id").GetString(), (await get.Json()).GetProperty("id").GetString());
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    [Fact]
    public async Task Returns_400_when_the_user_name_is_missing()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/users", new { email = "nobody@example.com" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.UserName", out _));
    }

    [Fact]
    public async Task Returns_400_when_a_role_or_a_group_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var role = await admin.PostJson("/api/admin/users", new { userName = TestData.NewName("user"), roles = new[] { "no-such-role" } });
        var group = await admin.PostJson("/api/admin/users", new { userName = TestData.NewName("user"), groups = new[] { "no-such-group" } });

        Assert.Equal(HttpStatusCode.BadRequest, role.StatusCode);
        Assert.Contains("no-such-role", await role.Text(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, group.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_password_is_too_weak_or_the_name_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, userName);

        var weak = await admin.PostJson("/api/admin/users", new { userName = TestData.NewName("user"), password = "abc" });
        var taken = await admin.PostJson("/api/admin/users", new { userName });

        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.True((await weak.Json()).GetProperty("errors").TryGetProperty("PasswordTooShort", out _));
        Assert.Equal(HttpStatusCode.BadRequest, taken.StatusCode);
        Assert.True((await taken.Json()).GetProperty("errors").TryGetProperty("DuplicateUserName", out _));
    }
}
