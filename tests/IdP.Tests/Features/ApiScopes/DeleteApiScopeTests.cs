// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ApiScopes;

public sealed class DeleteApiScopeTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_scope_is_gone()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var name = TestData.NewName("scope");
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson($"/api/admin/api-scopes/{name}", new { })).StatusCode);

        var response = await admin.Delete($"/api/admin/api-scopes/{name}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain((await admin.GetJson("/api/admin/api-scopes")).EnumerateArray(), s => s.GetProperty("name").GetString() == name);
    }

    [Fact]
    public async Task Returns_404_when_the_scope_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/api-scopes/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
