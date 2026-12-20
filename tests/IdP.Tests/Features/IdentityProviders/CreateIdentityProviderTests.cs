// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.IdentityProviders;

public sealed class CreateIdentityProviderTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_201_with_the_provider_without_its_secret_and_its_location()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        var alias = providers.Track(TestData.NewName("idp"));

        var response = await admin.PostJson("/api/admin/identity-providers", new
        {
            alias,
            displayName = " Corporate ",
            authority = " https://login.example.com/ ",
            clientId = " idp ",
            clientSecret = "secret",
            scopes = new[] { "profile", " email ", "profile", "" },
            showOnLoginPage = false,
            order = 3
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"http://localhost/api/admin/identity-providers/{alias}", response.Headers.Location?.ToString());
        var provider = await response.Json();
        Assert.Equal("Corporate", provider.GetProperty("displayName").GetString());
        Assert.Equal("https://login.example.com", provider.GetProperty("authority").GetString());
        Assert.Equal("idp", provider.GetProperty("clientId").GetString());
        Assert.True(provider.GetProperty("hasClientSecret").GetBoolean());
        Assert.False(provider.TryGetProperty("clientSecret", out _));
        Assert.Equal(["openid", "profile", "email"], provider.GetProperty("scopes").EnumerateArray().Select(s => s.GetString()));
        Assert.Equal($"/external/signin-{alias}", provider.GetProperty("callbackPath").GetString());
        Assert.Equal(3, provider.GetProperty("order").GetInt32());
        Assert.Equal(0, provider.GetProperty("linkedUsers").GetInt64());
    }

    [Theory]
    [InlineData("bad alias", "Corporate", "https://login.example.com", "idp", "Body.Alias")]
    [InlineData("local", "Corporate", "https://login.example.com", "idp", "Body.Alias")]
    [InlineData("ok", "", "https://login.example.com", "idp", "Body.DisplayName")]
    [InlineData("ok", "Corporate", "https://login.example.com", "", "Body.ClientId")]
    [InlineData("ok", "Corporate", "ftp://login.example.com", "idp", "Body.Authority")]
    [InlineData("ok", "Corporate", "login.example.com", "idp", "Body.Authority")]
    public async Task Returns_400_when_the_provider_is_not_valid(string alias, string displayName, string authority, string clientId, string field)
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        providers.Track(alias);

        var response = await admin.PostJson("/api/admin/identity-providers", new { alias, displayName, authority, clientId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Returns_400_when_the_alias_is_taken()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync("Original");

        var response = await admin.PostJson("/api/admin/identity-providers", IdentityProviderTestData.Body(alias, "Copy"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Json()).GetProperty("errors").TryGetProperty("alias", out _));
        Assert.Equal("Original", (await admin.GetJson($"/api/admin/identity-providers/{alias}")).GetProperty("displayName").GetString());
    }
}
