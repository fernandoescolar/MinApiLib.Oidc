// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.IdentityResources;

public sealed class CreateOrUpdateIdentityResourceTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_the_resource_and_its_location_when_it_is_new()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("idres");

        var response = await admin.PutJson($"/api/admin/identity-resources/{name}", new { displayName = "Department", userClaims = new[] { "department" } });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/admin/identity-resources/{name}", response.Headers.Location?.ToString());
        var resource = await response.Json();
        Assert.Equal(name, resource.GetProperty("name").GetString());
        Assert.Equal("department", Assert.Single(resource.GetProperty("userClaims").EnumerateArray()).GetString());
    }

    [Fact]
    public async Task Returns_200_when_it_replaces_an_existing_resource()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("idres");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/identity-resources/{name}", new { displayName = "First" })).StatusCode);

        var response = await admin.PutJson($"/api/admin/identity-resources/{name}", new { displayName = "Second" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal("Second", (await response.Json()).GetProperty("displayName").GetString());
    }

    [Theory]
    [InlineData("idres", "null", "Invalid identity resource.")]
    [InlineData("idres", """{"userClaims":"department"}""", "Invalid identity resource.")]
    [InlineData("with%20space", "{}", "The name may not be empty, have spaces or be longer than 200 characters.")]
    public async Task Returns_400_when_the_resource_is_not_valid(string name, string json, string message)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutRawJson($"/api/admin/identity-resources/{name}", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Text(), StringComparison.Ordinal);
    }
}
