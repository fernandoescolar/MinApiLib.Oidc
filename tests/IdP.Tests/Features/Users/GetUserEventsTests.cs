// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Users;

public sealed class GetUserEventsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_events_of_the_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var id = await TestData.CreateUserAsync(admin, TestData.NewName("user"));

        var response = await admin.Get($"/api/admin/users/{id}/events");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var events = (await response.Json()).EnumerateArray().ToList();
        var created = Assert.Single(events, e => e.GetProperty("name").GetString() == "User created");
        Assert.Equal(id, created.GetProperty("subjectId").GetString());
        Assert.True(created.TryGetProperty("details", out _));
    }

    [Fact]
    public async Task Returns_200_with_no_events_for_an_unknown_user()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Get($"/api/admin/users/{Guid.NewGuid():N}/events");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await response.Json()).EnumerateArray());
    }
}
