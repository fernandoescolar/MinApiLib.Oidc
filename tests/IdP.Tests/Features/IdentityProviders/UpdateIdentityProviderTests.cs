// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.IdentityProviders;

public sealed class UpdateIdentityProviderTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_the_changes_merged_into_the_provider()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync("Before");

        var response = await admin.PutJson($"/api/admin/identity-providers/{alias}", new { displayName = " After ", scopes = new[] { "email" }, enabled = false, autoProvision = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var provider = await response.Json();
        Assert.Equal("After", provider.GetProperty("displayName").GetString());
        Assert.Equal("https://login.example.com", provider.GetProperty("authority").GetString());
        Assert.Equal("idp", provider.GetProperty("clientId").GetString());
        Assert.True(provider.GetProperty("hasClientSecret").GetBoolean());
        Assert.Equal(["openid", "email"], provider.GetProperty("scopes").EnumerateArray().Select(s => s.GetString()));
        Assert.False(provider.GetProperty("enabled").GetBoolean());
        Assert.True(provider.GetProperty("autoProvision").GetBoolean());
        Assert.Equal("After", (await admin.GetJson($"/api/admin/identity-providers/{alias}")).GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task Returns_404_when_the_provider_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutJson("/api/admin/identity-providers/missing", new { displayName = "Nobody" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("""{"displayName":"  "}""")]
    [InlineData("""{"clientId":""}""")]
    public async Task Returns_400_when_a_required_member_is_emptied(string json)
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync("Unchanged");

        var response = await admin.PutRawJson($"/api/admin/identity-providers/{alias}", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Unchanged", (await admin.GetJson($"/api/admin/identity-providers/{alias}")).GetProperty("displayName").GetString());
    }

    [Theory]
    [InlineData("ftp://login.example.com")]
    [InlineData("not a url")]
    public async Task Returns_400_when_the_authority_is_not_an_http_url(string authority)
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();

        var response = await admin.PutJson($"/api/admin/identity-providers/{alias}", new { authority });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("authority", out _));
        Assert.Equal("https://login.example.com", (await admin.GetJson($"/api/admin/identity-providers/{alias}")).GetProperty("authority").GetString());
    }
}
