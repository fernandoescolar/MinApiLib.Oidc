// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ApiResources;

public sealed class RemoveApiResourceSecretTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_secret_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("api");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-resources/{name}", new { })).StatusCode);
        var added = await (await admin.PostJson($"/api/admin/api-resources/{name}/secrets", new { })).Json();
        var fingerprint = added.GetProperty("secret").GetProperty("id").GetString();

        var response = await admin.Delete($"/api/admin/api-resources/{name}/secrets/{fingerprint}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var resource = Assert.Single((await admin.GetJson("/api/admin/api-resources")).EnumerateArray(), r => r.GetProperty("name").GetString() == name);
        Assert.Empty(resource.GetProperty("secrets").EnumerateArray());
    }

    [Fact]
    public async Task Returns_404_when_the_resource_has_no_such_secret()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("api");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-resources/{name}", new { })).StatusCode);

        var response = await admin.Delete($"/api/admin/api-resources/{name}/secrets/0123456789abcdef");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Returns_404_when_the_resource_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/api-resources/missing/secrets/0123456789abcdef");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
