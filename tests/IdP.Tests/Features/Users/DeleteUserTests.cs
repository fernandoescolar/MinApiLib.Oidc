// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class DeleteUserTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_user_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);

        var response = await admin.Delete($"/api/admin/users/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Get($"/api/admin/users/{id}")).StatusCode);
        Assert.False(await TestData.CanSignInAsync(fixture, userName, TestData.Password));
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/users/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_administrators_delete_themselves()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var me = await admin.GetJson("/api/account/me");

        var response = await admin.Delete($"/api/admin/users/{me.GetProperty("id").GetString()}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.Get("/api/account/me")).StatusCode);
    }
}
