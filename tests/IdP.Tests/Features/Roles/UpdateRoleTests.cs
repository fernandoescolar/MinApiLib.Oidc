// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Roles;

public sealed class UpdateRoleTests(IdPFixture fixture)
{
    private static string NewName() => "role-" + Guid.NewGuid().ToString("N")[..8];

    private static async Task<string> CreateAsync(HttpClient admin, string name)
        => (await (await admin.PostJson("/api/admin/roles", new { name })).Json()).GetProperty("id").GetString()!;

    [Fact]
    public async Task Returns_200_and_renames_the_role_in_its_users()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = NewName();
        var id = await CreateAsync(admin, name);
        var user = await (await admin.PostJson("/api/admin/users", new { userName = "user-" + name, roles = new[] { name } })).Json();

        var response = await admin.PutJson($"/api/admin/roles/{id}", new { name = name + "-renamed", description = "Renamed" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var role = await response.Json();
        Assert.Equal(name + "-renamed", role.GetProperty("name").GetString());
        Assert.Equal("Renamed", role.GetProperty("description").GetString());
        Assert.Equal(1, role.GetProperty("users").GetInt64());
        var detail = await admin.GetJson($"/api/admin/users/{user.GetProperty("id").GetString()}");
        Assert.Equal([name + "-renamed"], detail.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
    }

    [Fact]
    public async Task Returns_404_when_the_role_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutJson("/api/admin/roles/missing", new { name = NewName() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_missing_or_too_long()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await CreateAsync(admin, NewName());

        var missing = await admin.PutJson($"/api/admin/roles/{id}", new { description = "No name" });
        var tooLong = await admin.PutJson($"/api/admin/roles/{id}", new { name = new string('x', 101) });

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.True((await missing.Json()).TryGetProperty("Body.Name", out _));
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var taken = NewName();
        await CreateAsync(admin, taken);
        var id = await CreateAsync(admin, NewName());

        var response = await admin.PutJson($"/api/admin/roles/{id}", new { name = taken });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("name", out _));
    }

    [Fact]
    public async Task Returns_400_when_a_built_in_role_is_renamed()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var roles = await admin.GetJson("/api/admin/roles");
        var id = roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == "admin").GetProperty("id").GetString();

        var response = await admin.PutJson($"/api/admin/roles/{id}", new { name = "superuser" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
