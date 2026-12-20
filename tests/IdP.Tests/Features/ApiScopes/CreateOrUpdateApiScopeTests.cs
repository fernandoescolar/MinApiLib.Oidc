// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ApiScopes;

public sealed class CreateOrUpdateApiScopeTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_the_scope_and_its_location_when_it_is_new()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("scope");

        var response = await admin.PutJson($"/api/admin/api-scopes/{name}", new { name = "ignored", displayName = "Reads things", required = true });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/admin/api-scopes/{name}", response.Headers.Location?.ToString());
        var scope = await response.Json();
        Assert.Equal(name, scope.GetProperty("name").GetString());
        Assert.Equal("Reads things", scope.GetProperty("displayName").GetString());
        Assert.True(scope.GetProperty("required").GetBoolean());
    }

    [Fact]
    public async Task Returns_200_when_it_replaces_an_existing_scope()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("scope");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-scopes/{name}", new { displayName = "First" })).StatusCode);

        var response = await admin.PutJson($"/api/admin/api-scopes/{name}", new { displayName = "Second" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal("Second", (await response.Json()).GetProperty("displayName").GetString());
        var scopes = await admin.GetJson("/api/admin/api-scopes");
        Assert.Equal("Second", Assert.Single(scopes.EnumerateArray(), s => s.GetProperty("name").GetString() == name).GetProperty("displayName").GetString());
    }

    [Theory]
    [InlineData("scope", "null", "Invalid API scope.")]
    [InlineData("scope", """{"required":"yes"}""", "Invalid API scope.")]
    [InlineData("with%20space", "{}", "The name may not be empty, have spaces or be longer than 200 characters.")]
    public async Task Returns_400_when_the_scope_is_not_valid(string name, string json, string message)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutRawJson($"/api/admin/api-scopes/{name}", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Text(), StringComparison.Ordinal);
    }
}
