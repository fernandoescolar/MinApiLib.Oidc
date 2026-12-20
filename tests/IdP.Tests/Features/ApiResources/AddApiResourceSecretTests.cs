// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ApiResources;

public sealed class AddApiResourceSecretTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_a_generated_secret_shown_once()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("api");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-resources/{name}", new { })).StatusCode);

        var response = await admin.PostJson($"/api/admin/api-resources/{name}/secrets", new { description = "Introspection" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("value").GetString()));
        Assert.Equal("Introspection", body.GetProperty("secret").GetProperty("description").GetString());
        Assert.Equal(16, body.GetProperty("secret").GetProperty("id").GetString()!.Length);
    }

    [Fact]
    public async Task Keeps_the_value_the_caller_chose()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("api");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-resources/{name}", new { })).StatusCode);

        var response = await admin.PostJson($"/api/admin/api-resources/{name}/secrets", new { value = "my-own-secret" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.Equal("my-own-secret", body.GetProperty("value").GetString());
        Assert.StartsWith("Created ", body.GetProperty("secret").GetProperty("description").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_404_when_the_resource_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/api-resources/missing/secrets", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
