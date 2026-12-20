// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Dashboard;

public sealed class GetDashboardTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_server_the_counts_and_the_last_week()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var disabled = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{disabled}", new { enabled = false })).StatusCode);

        var response = await admin.Get("/api/admin/dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dashboard = await response.Json();
        var server = dashboard.GetProperty("server");
        Assert.Equal("Test IdP", server.GetProperty("name").GetString());
        Assert.Equal("http://localhost/.well-known/openid-configuration", server.GetProperty("discovery").GetString());
        Assert.True(server.GetProperty("registrationEnabled").GetBoolean());
        var counts = dashboard.GetProperty("counts");
        Assert.True(counts.GetProperty("users").GetInt64() >= 2);
        Assert.True(counts.GetProperty("disabledUsers").GetInt64() >= 1);
        Assert.True(counts.GetProperty("newUsersThisWeek").GetInt64() >= 2);
        Assert.True(counts.GetProperty("eventsLast24h").GetProperty("successes").GetInt64() >= 1);
        var days = dashboard.GetProperty("signInsByDay").EnumerateArray().ToList();
        Assert.Equal(7, days.Count);
        Assert.Equal(DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), days[^1].GetProperty("date").GetString());
        Assert.True(days[^1].GetProperty("signIns").GetInt32() >= 1);
        Assert.InRange(dashboard.GetProperty("recentEvents").GetArrayLength(), 1, 10);
    }
}
