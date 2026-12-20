// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.IdentityProviders;

public sealed class GetIdentityProvidersTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_providers_sorted_by_order_and_name()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        var last = await providers.CreateAsync("A last", order: 100_001);
        var second = await providers.CreateAsync("B second", order: 100_000);
        var first = await providers.CreateAsync("A first", order: 100_000);

        var response = await admin.Get("/api/admin/identity-providers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var aliases = (await response.Json()).EnumerateArray().Select(p => p.GetProperty("alias").GetString()).Where(a => a == first || a == second || a == last).ToList();
        Assert.Equal([first, second, last], aliases);
    }
}
