// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Groups;

public sealed class RemoveGroupMemberTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_user_is_no_longer_a_member()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();
        var id = await GroupTestData.CreateGroupAsync(admin, name);
        var userId = await GroupTestData.CreateUserAsync(admin, "user-" + name);
        await admin.PostJson($"/api/admin/groups/{id}/members", new { userId });

        var response = await admin.Delete($"/api/admin/groups/{id}/members/{userId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var group = await admin.GetJson($"/api/admin/groups/{id}");
        Assert.Empty(group.GetProperty("members").EnumerateArray());
    }

    [Fact]
    public async Task Returns_204_when_the_user_was_not_a_member()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await GroupTestData.CreateGroupAsync(admin, GroupTestData.NewName());

        var response = await admin.Delete($"/api/admin/groups/{id}/members/missing");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
