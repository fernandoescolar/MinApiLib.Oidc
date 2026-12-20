// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Roles;

public sealed class DeleteRoleTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_takes_the_role_from_its_users()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = "role-" + Guid.NewGuid().ToString("N")[..8];
        var id = (await (await admin.PostJson("/api/admin/roles", new { name })).Json()).GetProperty("id").GetString();
        var user = await (await admin.PostJson("/api/admin/users", new { userName = "user-" + name, roles = new[] { name } })).Json();

        var response = await admin.Delete($"/api/admin/roles/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var roles = await admin.GetJson("/api/admin/roles");
        Assert.DoesNotContain(roles.EnumerateArray(), r => r.GetProperty("name").GetString() == name);
        var detail = await admin.GetJson($"/api/admin/users/{user.GetProperty("id").GetString()}");
        Assert.Empty(detail.GetProperty("roles").EnumerateArray());
    }

    [Fact]
    public async Task Returns_404_when_the_role_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/roles/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_role_is_built_in()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var roles = await admin.GetJson("/api/admin/roles");
        var id = roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == "admin").GetProperty("id").GetString();

        var response = await admin.Delete($"/api/admin/roles/{id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("errors", out _));
    }
}
