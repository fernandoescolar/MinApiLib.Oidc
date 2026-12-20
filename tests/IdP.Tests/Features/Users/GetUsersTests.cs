// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class GetUsersTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_users_that_match()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var id = await TestData.CreateUserAsync(admin, userName);

        var response = await admin.Get("/api/admin/users?q=" + userName);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Json();
        Assert.Equal(1, page.GetProperty("total").GetInt64());
        var user = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(id, user.GetProperty("id").GetString());
        Assert.Equal(userName, user.GetProperty("userName").GetString());
        Assert.Equal(userName, user.GetProperty("displayName").GetString());
        Assert.True(user.GetProperty("enabled").GetBoolean());
        Assert.False(user.GetProperty("lockedOut").GetBoolean());
    }

    [Fact]
    public async Task Filters_by_role_and_by_enabled()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var admins = await admin.GetJson("/api/admin/users?role=admin&enabled=true");
        var none = await admin.GetJson("/api/admin/users?role=admin&enabled=false&q=" + IdPFixture.AdminUserName);

        Assert.Contains(admins.GetProperty("items").EnumerateArray(), u => u.GetProperty("userName").GetString() == IdPFixture.AdminUserName);
        Assert.Equal(0, none.GetProperty("total").GetInt64());
    }

    [Theory]
    [InlineData("pageSize=-1", 1, 1)]
    [InlineData("pageSize=0&page=0", 1, 1)]
    [InlineData("pageSize=100000&page=2", 2, 200)]
    public async Task Keeps_the_paging_within_its_limits(string query, int pageNumber, int pageSize)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var page = await admin.GetJson("/api/admin/users?" + query);

        Assert.Equal(pageNumber, page.GetProperty("pageNumber").GetInt32());
        Assert.Equal(pageSize, page.GetProperty("pageSize").GetInt32());
        Assert.True(page.GetProperty("items").GetArrayLength() <= pageSize);
    }
}
