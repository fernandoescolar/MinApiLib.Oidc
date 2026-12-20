// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Groups;

public sealed class AddGroupMemberTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_user_is_a_member()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();
        var id = await GroupTestData.CreateGroupAsync(admin, name);
        var userId = await GroupTestData.CreateUserAsync(admin, "user-" + name);

        var response = await admin.PostJson($"/api/admin/groups/{id}/members", new { userId });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var group = await admin.GetJson($"/api/admin/groups/{id}");
        Assert.Equal(userId, Assert.Single(group.GetProperty("members").EnumerateArray()).GetProperty("id").GetString());
    }

    [Fact]
    public async Task Returns_404_when_the_group_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userId = await GroupTestData.CreateUserAsync(admin, "user-" + GroupTestData.NewName());

        var response = await admin.PostJson("/api/admin/groups/missing/members", new { userId });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_user_is_missing()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await GroupTestData.CreateGroupAsync(admin, GroupTestData.NewName());

        var response = await admin.PostJson($"/api/admin/groups/{id}/members", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.UserId", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await GroupTestData.CreateGroupAsync(admin, GroupTestData.NewName());

        var response = await admin.PostJson($"/api/admin/groups/{id}/members", new { userId = "missing" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("userId", out _));
    }
}
