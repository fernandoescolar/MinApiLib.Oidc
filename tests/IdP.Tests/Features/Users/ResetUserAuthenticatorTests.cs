// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class ResetUserAuthenticatorTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_second_factor_is_off()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        await TestData.ChangeUserAsync(fixture, id, async (users, user) =>
        {
            await users.ResetAuthenticatorKeyAsync(user);
            await users.SetTwoFactorEnabledAsync(user, true);
            await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        });
        Assert.True((await admin.GetJson($"/api/admin/users/{id}")).GetProperty("twoFactorEnabled").GetBoolean());

        var response = await admin.PostRawJson($"/api/admin/users/{id}/actions/reset-authenticator", "{}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var user = await admin.GetJson($"/api/admin/users/{id}");
        Assert.False(user.GetProperty("twoFactorEnabled").GetBoolean());
        Assert.Equal(0, user.GetProperty("recoveryCodesLeft").GetInt32());
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostRawJson("/api/admin/users/missing/actions/reset-authenticator", "{}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
