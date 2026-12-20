// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ApiResources;

public sealed class DeleteApiResourceTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_resource_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("api");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-resources/{name}", new { })).StatusCode);

        var response = await admin.Delete($"/api/admin/api-resources/{name}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain((await admin.GetJson("/api/admin/api-resources")).EnumerateArray(), r => r.GetProperty("name").GetString() == name);
    }

    [Fact]
    public async Task Returns_404_when_the_resource_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/api-resources/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
