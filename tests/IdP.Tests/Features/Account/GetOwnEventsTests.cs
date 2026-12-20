// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Account;

public sealed class GetOwnEventsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_events_of_the_user_newest_first()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;

        var response = await browser.Get("/api/account/events");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var events = (await response.Json()).EnumerateArray().ToList();
        Assert.Contains(events, e => e.GetProperty("name").GetString() == "User created");
        Assert.Contains(events, e => e.GetProperty("name").GetString() == "User Login Success");
        var times = events.Select(e => e.GetProperty("timeStamp").GetDateTime()).ToList();
        Assert.Equal(times.OrderDescending(), times);
    }

    [Fact]
    public async Task Returns_200_without_the_events_of_other_users()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (signedIn, _, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        var other = TestData.NewName("other");
        await TestData.CreateUserAsync(admin, other);

        var response = await browser.Get("/api/account/events");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single((await response.Json()).EnumerateArray(), e => e.GetProperty("name").GetString() == "User created");
    }
}