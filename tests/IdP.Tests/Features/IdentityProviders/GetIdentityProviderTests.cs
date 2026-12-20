// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.IdentityProviders;

public sealed class GetIdentityProviderTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_provider_and_how_many_users_linked_it()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync("Readable");
        var userId = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        await TestData.AddLoginAsync(fixture, userId, alias);

        var response = await admin.Get($"/api/admin/identity-providers/{alias}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var provider = await response.Json();
        Assert.Equal(alias, provider.GetProperty("alias").GetString());
        Assert.Equal("Readable", provider.GetProperty("displayName").GetString());
        Assert.True(provider.GetProperty("hasClientSecret").GetBoolean());
        Assert.False(provider.TryGetProperty("clientSecret", out _));
        Assert.Equal(1, provider.GetProperty("linkedUsers").GetInt64());
    }

    [Fact]
    public async Task Returns_404_when_the_provider_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get("/api/admin/identity-providers/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
