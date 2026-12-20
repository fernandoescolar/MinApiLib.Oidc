// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class ConfirmUserEmailTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_email_is_confirmed()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));

        var response = await admin.PostRawJson($"/api/admin/users/{id}/actions/confirm-email", "{}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True((await admin.GetJson($"/api/admin/users/{id}")).GetProperty("emailConfirmed").GetBoolean());
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostRawJson("/api/admin/users/missing/actions/confirm-email", "{}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
