// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Groups;

public sealed class GetGroupsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_groups_and_their_member_counts()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();
        var id = await GroupTestData.CreateGroupAsync(admin, name);
        var userId = await GroupTestData.CreateUserAsync(admin, "user-" + name);
        await admin.PostJson($"/api/admin/groups/{id}/members", new { userId });

        var response = await admin.Get("/api/admin/groups");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var group = (await response.Json()).EnumerateArray().Single(g => g.GetProperty("id").GetString() == id);
        Assert.Equal(name, group.GetProperty("name").GetString());
        Assert.Equal(1, group.GetProperty("members").GetInt64());
    }
}
