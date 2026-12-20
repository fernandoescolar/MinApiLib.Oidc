// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class RemoveUserLoginTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_account_is_unlinked()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        await TestData.AddLoginAsync(fixture, id, "corp");
        await TestData.AddLoginAsync(fixture, id, "other");

        var response = await admin.Delete($"/api/admin/users/{id}/logins/corp");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var logins = (await admin.GetJson($"/api/admin/users/{id}")).GetProperty("logins");
        Assert.Equal("other", Assert.Single(logins.EnumerateArray()).GetProperty("provider").GetString());
    }

    [Fact]
    public async Task Returns_204_when_no_account_of_the_provider_was_linked()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));

        var response = await admin.Delete($"/api/admin/users/{id}/logins/corp");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/users/missing/logins/corp");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
