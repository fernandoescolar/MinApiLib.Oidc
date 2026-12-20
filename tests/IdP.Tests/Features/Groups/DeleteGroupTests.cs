// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Groups;

public sealed class DeleteGroupTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_takes_the_group_from_its_members()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();
        var id = await GroupTestData.CreateGroupAsync(admin, name);
        var userId = await GroupTestData.CreateUserAsync(admin, "user-" + name);
        await admin.PostJson($"/api/admin/groups/{id}/members", new { userId });

        var response = await admin.Delete($"/api/admin/groups/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Get($"/api/admin/groups/{id}")).StatusCode);
        var user = await admin.GetJson($"/api/admin/users/{userId}");
        Assert.Empty(user.GetProperty("groups").EnumerateArray());
    }

    [Fact]
    public async Task Returns_404_when_the_group_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/groups/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
