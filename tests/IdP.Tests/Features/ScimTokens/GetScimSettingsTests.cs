// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ScimTokens;

public sealed class GetScimSettingsTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_base_url_and_the_tokens_newest_first()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var first = TestData.NewName("token");
        var second = TestData.NewName("token");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/scim/tokens", new { name = first })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/scim/tokens", new { name = second })).StatusCode);

        var response = await admin.Get("/api/admin/scim");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var settings = await response.Json();
        Assert.Equal("http://localhost/scim/v2", settings.GetProperty("baseUrl").GetString());
        var tokens = settings.GetProperty("tokens").EnumerateArray().ToList();
        Assert.Contains(tokens, t => t.GetProperty("name").GetString() == first);
        Assert.Contains(tokens, t => t.GetProperty("name").GetString() == second);
        var created = tokens.Select(t => t.GetProperty("createdAt").GetDateTime()).ToList();
        Assert.Equal(created.OrderDescending(), created);
        Assert.DoesNotContain(settings.GetProperty("tokens").EnumerateArray(), t => t.TryGetProperty("value", out _) || t.TryGetProperty("hash", out _));
    }
}
