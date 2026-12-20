// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ScimTokens;

public sealed class DeleteScimTokenTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_204_and_the_token_no_longer_authenticates()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var created = await (await admin.PostJson("/api/admin/scim/tokens", new { name = "Revoked" })).Json();
        var id = created.GetProperty("token").GetProperty("id").GetString();

        var response = await admin.Delete($"/api/admin/scim/tokens/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain((await admin.GetJson("/api/admin/scim")).GetProperty("tokens").EnumerateArray(), t => t.GetProperty("id").GetString() == id);
        using var scim = fixture.Factory.CreateClient();
        scim.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", created.GetProperty("value").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await scim.Get("/scim/v2/Users")).StatusCode);
    }

    [Fact]
    public async Task Returns_404_when_the_token_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.Delete("/api/admin/scim/tokens/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
