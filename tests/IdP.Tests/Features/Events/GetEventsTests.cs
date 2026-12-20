// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Events;

public sealed class GetEventsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_events_that_match_newest_first()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        var userId = await TestData.CreateUserAsync(admin, userName);
        await TestData.CanSignInAsync(fixture, userName, TestData.Password);

        var response = await admin.Get($"/api/admin/events?subjectId={userId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Json();
        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(items.Count, page.GetProperty("total").GetInt64());
        Assert.All(items, e => Assert.Equal(userId, e.GetProperty("subjectId").GetString()));
        Assert.Contains(items, e => e.GetProperty("name").GetString() == "User Login Success" && e.GetProperty("category").GetString() == "Authentication");
        var times = items.Select(e => e.GetProperty("timeStamp").GetDateTime()).ToList();
        Assert.Equal(times.OrderDescending(), times);
    }

    [Fact]
    public async Task Filters_by_name_type_category_and_text()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userName = TestData.NewName("user");
        await TestData.CreateUserAsync(admin, userName);
        await TestData.CanSignInAsync(fixture, userName, "Wrong-123456");

        var page = await admin.GetJson($"/api/admin/events?q={userName.ToUpperInvariant()}&type=Failure&category=Authentication&name=User%20Login%20Failure");

        var failure = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal("Failure", failure.GetProperty("eventType").GetString());
        Assert.Equal(userName, failure.GetProperty("username").GetString());
    }

    [Fact]
    public async Task Filters_by_time()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var before = await admin.GetJson("/api/admin/events?to=2000-01-01T00:00:00Z");
        var after = await admin.GetJson($"/api/admin/events?from={DateTime.UtcNow.AddYears(1):O}");
        var all = await admin.GetJson("/api/admin/events?from=2000-01-01T00:00:00Z");

        Assert.Equal(0, before.GetProperty("total").GetInt64());
        Assert.Equal(0, after.GetProperty("total").GetInt64());
        Assert.True(all.GetProperty("total").GetInt64() > 0);
    }

    [Theory]
    [InlineData("?page=2&pageSize=1", 2, 1)]
    [InlineData("?page=0&pageSize=0", 1, 1)]
    [InlineData("?pageSize=1000", 1, 200)]
    public async Task Keeps_the_paging_within_its_limits(string query, int pageNumber, int pageSize)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var page = await admin.GetJson("/api/admin/events" + query);

        Assert.Equal(pageNumber, page.GetProperty("pageNumber").GetInt32());
        Assert.Equal(pageSize, page.GetProperty("pageSize").GetInt32());
        Assert.True(page.GetProperty("items").GetArrayLength() <= pageSize);
    }
}
