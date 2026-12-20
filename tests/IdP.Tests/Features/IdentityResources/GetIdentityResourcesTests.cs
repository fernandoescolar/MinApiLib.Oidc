// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.IdentityResources;

public sealed class GetIdentityResourcesTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_resources_sorted_by_name()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get("/api/admin/identity-resources");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var names = (await response.Json()).EnumerateArray().Select(r => r.GetProperty("name").GetString()!).ToList();
        Assert.Contains("openid", names);
        Assert.Contains("profile", names);
        Assert.Equal(names.Order(StringComparer.Ordinal), names);
    }
}
