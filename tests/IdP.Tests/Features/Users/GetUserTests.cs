// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class GetUserTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_user_its_groups_and_its_effective_roles()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var group = await (await admin.PostJson("/api/admin/groups", new { name = TestData.NewName("group"), roles = new[] { "admin" } })).Json();
        var created = await (await admin.PostJson("/api/admin/users", new { userName, password = TestData.Password, groups = new[] { group.GetProperty("id").GetString() } })).Json();
        var id = created.GetProperty("id").GetString()!;
        var passkeyId = await TestData.AddPasskeyAsync(fixture, id);
        await TestData.AddLoginAsync(fixture, id, "corp");

        var response = await admin.Get($"/api/admin/users/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Json();
        Assert.Equal(userName, user.GetProperty("userName").GetString());
        Assert.True(user.GetProperty("hasPassword").GetBoolean());
        Assert.Empty(user.GetProperty("roles").EnumerateArray());
        Assert.Equal(["admin"], user.GetProperty("effectiveRoles").EnumerateArray().Select(r => r.GetString()));
        Assert.Equal(group.GetProperty("name").GetString(), Assert.Single(user.GetProperty("groups").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal(passkeyId, Assert.Single(user.GetProperty("passkeys").EnumerateArray()).GetProperty("id").GetString());
        Assert.Equal("corp", Assert.Single(user.GetProperty("logins").EnumerateArray()).GetProperty("provider").GetString());
        Assert.False(user.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get("/api/admin/users/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
