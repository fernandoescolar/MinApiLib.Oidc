// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Groups;

public sealed class CreateGroupTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_a_location_that_resolves()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();

        var response = await admin.PostJson("/api/admin/groups", new { name, description = "Staff", roles = new[] { "admin" }, attributes = new { team = "core" } });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var group = await response.Json();
        Assert.Equal(name, group.GetProperty("name").GetString());
        Assert.Equal(["admin"], group.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
        Assert.Equal("core", group.GetProperty("attributes").GetProperty("team").GetString());
        Assert.Equal(0, group.GetProperty("members").GetInt64());

        Assert.NotNull(response.Headers.Location);
        var get = await admin.Get(response.Headers.Location.PathAndQuery);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(name, (await get.Json()).GetProperty("group").GetProperty("name").GetString());
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_missing()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/groups", new { description = "No name" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.Name", out _));
    }

    [Fact]
    public async Task Returns_400_when_a_role_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/groups", new { name = GroupTestData.NewName(), roles = new[] { "no-such-role" } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("roles", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = GroupTestData.NewName();
        await GroupTestData.CreateGroupAsync(admin, name);

        var response = await admin.PostJson("/api/admin/groups", new { name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("name", out _));
    }
}
