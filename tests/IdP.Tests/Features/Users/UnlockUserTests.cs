// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class UnlockUserTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_user_can_sign_in_again()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);
        await TestData.ChangeUserAsync(fixture, id, async (users, user) =>
        {
            await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddHours(1));
            await users.AccessFailedAsync(user);
        });
        Assert.False(await TestData.CanSignInAsync(fixture, userName, TestData.Password));

        var response = await admin.PostRawJson($"/api/admin/users/{id}/actions/unlock", "{}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var user = await admin.GetJson($"/api/admin/users/{id}");
        Assert.Equal(JsonValueKind.Null, user.GetProperty("lockoutEnd").ValueKind);
        Assert.Equal(0, user.GetProperty("accessFailedCount").GetInt32());
        Assert.True(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostRawJson("/api/admin/users/missing/actions/unlock", "{}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
