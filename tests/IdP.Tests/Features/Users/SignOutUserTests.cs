// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class SignOutUserTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_ends_the_sessions_of_the_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (browser, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var user = browser;
        Assert.Equal(HttpStatusCode.OK, (await user.Get("/api/account/me")).StatusCode);

        var response = await admin.PostRawJson($"/api/admin/users/{id}/actions/sign-out", "{}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Get("/api/account/me")).StatusCode);
    }

    [Fact]
    public async Task Returns_404_when_the_user_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostRawJson("/api/admin/users/missing/actions/sign-out", "{}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
