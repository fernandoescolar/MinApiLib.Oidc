// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Events;

public sealed class GetEventFiltersTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_categories_names_and_types_there_are()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get("/api/admin/events/filters");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var filters = await response.Json();
        var categories = filters.GetProperty("categories").EnumerateArray().Select(c => c.GetString()!).ToList();
        var names = filters.GetProperty("names").EnumerateArray().Select(n => n.GetString()!).ToList();
        Assert.Contains("Authentication", categories);
        Assert.Contains("User Login Success", names);
        Assert.Equal(categories.Order(StringComparer.Ordinal), categories);
        Assert.Equal(names.Order(StringComparer.Ordinal), names);
        Assert.Equal(["Success", "Failure", "Information", "Error"], filters.GetProperty("types").EnumerateArray().Select(t => t.GetString()));
    }
}
