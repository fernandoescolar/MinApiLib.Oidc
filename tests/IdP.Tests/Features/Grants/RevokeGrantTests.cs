// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Grants;

public sealed class RevokeGrantTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_grant_listed_by_its_key_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var userId = await TestData.CreateUserAsync(admin, TestData.NewName("user"));
        await FlowTestData.StoreGrantAsync(fixture, userId, "some-client");
        var listed = Assert.Single((await admin.GetJson($"/api/admin/grants?subjectId={userId}")).GetProperty("items").EnumerateArray());

        var response = await admin.Delete($"/api/admin/grants/{listed.GetProperty("key").GetString()}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, (await admin.GetJson($"/api/admin/grants?subjectId={userId}")).GetProperty("total").GetInt64());
    }

    [Fact]
    public async Task Returns_204_for_a_grant_that_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/grants/missing");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
