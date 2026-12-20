// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ApiScopes;

public sealed class GetApiScopesTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_scopes_sorted_by_name()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get("/api/admin/api-scopes");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var scopes = (await response.Json()).EnumerateArray().ToList();
        var seeded = Assert.Single(scopes, s => s.GetProperty("name").GetString() == "orders.read");
        Assert.Equal("Read orders", seeded.GetProperty("displayName").GetString());
        var names = scopes.Select(s => s.GetProperty("name").GetString()!).ToList();
        Assert.Equal(names.Order(StringComparer.Ordinal), names);
    }
}
