// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class GetProfileTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_user_as_it_sees_itself()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, userName) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/api/account/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Json();
        Assert.Equal(id, me.GetProperty("id").GetString());
        Assert.Equal(userName, me.GetProperty("userName").GetString());
        Assert.Equal(userName + "@example.com", me.GetProperty("email").GetString());
        Assert.True(me.GetProperty("hasPassword").GetBoolean());
        Assert.False(me.GetProperty("twoFactorEnabled").GetBoolean());
        Assert.Empty(me.GetProperty("passkeys").EnumerateArray());
        Assert.Empty(me.GetProperty("roles").EnumerateArray());
    }

    [Fact]
    public async Task Returns_401_problem_details_when_the_user_was_deleted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, id, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        (await admin.Delete($"/api/admin/users/{id}")).EnsureSuccessStatusCode();

        var response = await browser.Get("/api/account/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
