// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.ScimTokens;

public sealed class CreateScimTokenTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_the_token_and_its_value_that_authenticates()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var expiresAt = DateTime.UtcNow.AddDays(30);

        var response = await admin.PostJson("/api/admin/scim/tokens", new { name = "  Directory sync ", expiresAt });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Json();
        var token = body.GetProperty("token");
        Assert.Equal("Directory sync", token.GetProperty("name").GetString());
        Assert.Equal(IdPFixture.AdminUserName, token.GetProperty("createdBy").GetString());
        Assert.False(token.GetProperty("expired").GetBoolean());
        Assert.Equal($"/api/admin/scim/tokens/{token.GetProperty("id").GetString()}", response.Headers.Location?.ToString());

        using var scim = fixture.Factory.CreateClient();
        scim.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("value").GetString());
        Assert.Equal(HttpStatusCode.OK, (await scim.Get("/scim/v2/Users")).StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"name":"   "}""")]
    public async Task Returns_400_when_there_is_no_name(string json)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostRawJson("/api/admin/scim/tokens", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.Name", out _));
    }

    [Fact]
    public async Task Returns_400_when_the_name_is_too_long()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/scim/tokens", new { name = new string('x', 101) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns_400_when_the_expiration_is_in_the_past()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/scim/tokens", new { name = "Expired", expiresAt = DateTime.UtcNow.AddMinutes(-1) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty("Body.ExpiresAt", out _));
    }
}
