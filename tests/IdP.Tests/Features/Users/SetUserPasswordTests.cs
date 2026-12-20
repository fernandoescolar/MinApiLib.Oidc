// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class SetUserPasswordTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_new_password_signs_in()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);

        var response = await admin.PutJson($"/api/admin/users/{id}/password", new { password = "Other-654321" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(await TestData.CanSignInAsync(fixture, userName, "Other-654321"));
        Assert.False(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    [Fact]
    public async Task Gives_a_first_password_to_a_user_without_one()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName, password: null);

        var response = await admin.PutJson($"/api/admin/users/{id}/password", new { password = TestData.Password });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutJson("/api/admin/users/missing/password", new { password = TestData.Password });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_and_keeps_the_password_when_there_is_no_new_one()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);

        var response = await admin.PutRawJson($"/api/admin/users/{id}/password", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.Password", out _));
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    /// <summary>It used to remove the password before checking the new one, leaving the user with none.</summary>
    [Fact]
    public async Task Returns_400_and_keeps_the_password_when_the_new_one_is_too_weak()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);

        var response = await admin.PutJson($"/api/admin/users/{id}/password", new { password = "abc" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("PasswordTooShort", out _));
        Assert.True((await admin.GetJson($"/api/admin/users/{id}")).GetProperty("hasPassword").GetBoolean());
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }
}
