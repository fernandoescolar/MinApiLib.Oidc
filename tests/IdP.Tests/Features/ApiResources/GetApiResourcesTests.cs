// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ApiResources;

public sealed class GetApiResourcesTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_resources_and_their_secrets_by_fingerprint()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("api");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-resources/{name}", new { displayName = "Listed" })).StatusCode);
        var added = await (await admin.PostJson($"/api/admin/api-resources/{name}/secrets", new { description = "listed" })).Json();

        var response = await admin.Get("/api/admin/api-resources");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resources = (await response.Json()).EnumerateArray().ToList();
        var resource = Assert.Single(resources, r => r.GetProperty("name").GetString() == name);
        var secret = Assert.Single(resource.GetProperty("secrets").EnumerateArray());
        Assert.Equal(added.GetProperty("secret").GetProperty("id").GetString(), secret.GetProperty("id").GetString());
        Assert.False(secret.TryGetProperty("value", out _));
        var names = resources.Select(r => r.GetProperty("name").GetString()!).ToList();
        Assert.Equal(names.Order(StringComparer.Ordinal), names);
    }
}
