// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Groups;

public sealed class UpdateGroupTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_updated_group()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();
        var id = await GroupTestData.CreateGroupAsync(admin, name);

        var response = await admin.PutJson($"/api/admin/groups/{id}", new { name = name + "-renamed", description = "Renamed", roles = new[] { "admin" } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var group = await response.Json();
        Assert.Equal(name + "-renamed", group.GetProperty("name").GetString());
        Assert.Equal("Renamed", group.GetProperty("description").GetString());
        Assert.Equal(["admin"], group.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
    }

    [Fact]
    public async Task Keeps_the_roles_when_they_are_left_out()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();
        var created = await (await admin.PostJson("/api/admin/groups", new { name, roles = new[] { "admin" } })).Json();

        var response = await admin.PutJson($"/api/admin/groups/{created.GetProperty("id").GetString()}", new { name });

        Assert.Equal(["admin"], (await response.Json()).GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
    }

    [Fact]
    public async Task Returns_404_when_the_group_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutJson("/api/admin/groups/missing", new { name = GroupTestData.NewName() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_missing()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await GroupTestData.CreateGroupAsync(admin, GroupTestData.NewName());

        var response = await admin.PutJson($"/api/admin/groups/{id}", new { description = "No name" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.Name", out _));
    }

    [Fact]
    public async Task Returns_400_when_a_role_does_not_exist_or_the_name_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var taken = GroupTestData.NewName();
        await GroupTestData.CreateGroupAsync(admin, taken);
        var name = GroupTestData.NewName();
        var id = await GroupTestData.CreateGroupAsync(admin, name);

        var unknownRole = await admin.PutJson($"/api/admin/groups/{id}", new { name, roles = new[] { "no-such-role" } });
        var duplicate = await admin.PutJson($"/api/admin/groups/{id}", new { name = taken });

        Assert.Equal(HttpStatusCode.BadRequest, unknownRole.StatusCode);
        Assert.True((await unknownRole.Json()).GetProperty("errors").TryGetProperty("roles", out _));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.True((await duplicate.Json()).GetProperty("errors").TryGetProperty("name", out _));
    }
}
