// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ApiResources;

public sealed class CreateOrUpdateApiResourceTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_the_resource_and_its_location_when_it_is_new()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("api");

        var response = await admin.PutJson($"/api/admin/api-resources/{name}", new { displayName = "Orders API", scopes = new[] { "orders.read" } });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/admin/api-resources/{name}", response.Headers.Location?.ToString());
        var resource = await response.Json();
        Assert.Equal(name, resource.GetProperty("name").GetString());
        Assert.Equal("orders.read", Assert.Single(resource.GetProperty("scopes").EnumerateArray()).GetString());
        Assert.Empty(resource.GetProperty("secrets").EnumerateArray());
        Assert.False(resource.TryGetProperty("apiSecrets", out _));
    }

    [Fact]
    public async Task Returns_200_and_keeps_the_secrets_when_it_replaces_an_existing_resource()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("api");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-resources/{name}", new { displayName = "First" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostJson($"/api/admin/api-resources/{name}/secrets", new { })).StatusCode);

        var response = await admin.PutJson($"/api/admin/api-resources/{name}", new { displayName = "Second", apiSecrets = new[] { new { value = "injected" } } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(response.Headers.Location);
        var resource = await response.Json();
        Assert.Equal("Second", resource.GetProperty("displayName").GetString());
        Assert.Single(resource.GetProperty("secrets").EnumerateArray());
    }

    [Theory]
    [InlineData("api", "null", "Invalid API resource.")]
    [InlineData("api", """{"scopes":"orders.read"}""", "Invalid API resource.")]
    [InlineData("with%20space", "{}", "The name may not be empty, have spaces or be longer than 200 characters.")]
    public async Task Returns_400_when_the_resource_is_not_valid(string name, string json, string message)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutRawJson($"/api/admin/api-resources/{name}", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Text(), StringComparison.Ordinal);
    }
}
