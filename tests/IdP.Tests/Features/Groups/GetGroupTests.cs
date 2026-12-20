// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Groups;

public sealed class GetGroupTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_group_and_its_members()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();
        var id = await GroupTestData.CreateGroupAsync(admin, name);
        var userId = await GroupTestData.CreateUserAsync(admin, "user-" + name);
        await admin.PostJson($"/api/admin/groups/{id}/members", new { userId });

        var response = await admin.Get($"/api/admin/groups/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.Equal(name, body.GetProperty("group").GetProperty("name").GetString());
        Assert.Equal(1, body.GetProperty("group").GetProperty("members").GetInt64());
        var member = Assert.Single(body.GetProperty("members").EnumerateArray());
        Assert.Equal(userId, member.GetProperty("id").GetString());
        Assert.Equal("user-" + name, member.GetProperty("userName").GetString());
        Assert.True(member.GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public async Task Returns_404_when_the_group_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get("/api/admin/groups/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
