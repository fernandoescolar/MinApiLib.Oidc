// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Roles;

public sealed class GetRolesTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_roles_and_their_user_counts()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = "role-" + Guid.NewGuid().ToString("N")[..8];
        await admin.PostJson("/api/admin/roles", new { name });
        await admin.PostJson("/api/admin/users", new { userName = "user-" + name, roles = new[] { name } });

        var response = await admin.Get("/api/admin/roles");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var roles = (await response.Json()).EnumerateArray().ToList();
        var created = roles.Single(r => r.GetProperty("name").GetString() == name);
        Assert.Equal(1, created.GetProperty("users").GetInt64());
        Assert.False(created.GetProperty("builtIn").GetBoolean());
        Assert.True(roles.Single(r => r.GetProperty("name").GetString() == "admin").GetProperty("builtIn").GetBoolean());
    }
}
