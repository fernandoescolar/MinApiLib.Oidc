// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Grants;

public sealed class RevokeGrantsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_revokes_only_the_grants_that_match()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userId = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        var otherId = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        await FlowTestData.StoreGrantAsync(fixture, userId, "client-a");
        await FlowTestData.StoreGrantAsync(fixture, userId, "client-b");
        await FlowTestData.StoreGrantAsync(fixture, otherId, "client-a");

        var response = await admin.Delete($"/api/admin/grants?subjectId={userId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, (await admin.GetJson($"/api/admin/grants?subjectId={userId}")).GetProperty("total").GetInt64());
        Assert.Equal(1, (await admin.GetJson($"/api/admin/grants?subjectId={otherId}")).GetProperty("total").GetInt64());
    }

    [Fact]
    public async Task Returns_400_and_revokes_nothing_without_a_filter()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userId = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        await FlowTestData.StoreGrantAsync(fixture, userId, "client-a");

        var response = await admin.Delete("/api/admin/grants");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Give a subjectId, a clientId or a sessionId.", await response.Text(), StringComparison.Ordinal);
        Assert.Equal(1, (await admin.GetJson($"/api/admin/grants?subjectId={userId}")).GetProperty("total").GetInt64());
    }
}
