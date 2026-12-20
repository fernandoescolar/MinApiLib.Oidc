// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SignIn;

public sealed class GetExternalChallengeTests(IdPFixture fixture)
{
    /// <summary>The provider's metadata, so the handler needs no network to send the browser there.</summary>
    private Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectOptions Offline(string alias)
    {
        var options = fixture.Factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectOptions>>().Get(alias);
        options.Configuration = new Microsoft.IdentityModel.Protocols.OpenIdConnect.OpenIdConnectConfiguration
        {
            Issuer = "https://login.example.com",
            AuthorizationEndpoint = "https://login.example.com/authorize"
        };
        options.ConfigurationManager = new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<Microsoft.IdentityModel.Protocols.OpenIdConnect.OpenIdConnectConfiguration>(options.Configuration);
        return options;
    }

    private static IDictionary<string, string?> Items(Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectOptions options, Uri location)
    {
        var state = System.Web.HttpUtility.ParseQueryString(location.Query)["state"]!;
        return options.StateDataFormat.Unprotect(state)!.Items;
    }

    [Fact]
    public async Task Sends_the_browser_to_the_provider_with_the_return_url()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var options = Offline(alias);
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get($"/external/challenge?scheme={alias}&returnUrl=%2Faccount%2Fsecurity");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        Assert.StartsWith("https://login.example.com/authorize?client_id=idp&", location.ToString(), StringComparison.Ordinal);
        Assert.Contains("redirect_uri=" + Uri.EscapeDataString($"http://localhost/external/signin-{alias}"), location.ToString(), StringComparison.Ordinal);
        var items = Items(options, location);
        Assert.Equal(alias, items["scheme"]);
        Assert.Equal("/account/security", items["returnUrl"]);
        Assert.Equal("signin", items["mode"]);
    }

    [Fact]
    public async Task Replaces_a_return_url_that_leaves_the_server()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var options = Offline(alias);
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get($"/external/challenge?scheme={alias}&returnUrl=https%3A%2F%2Fevil.example.com");

        Assert.Equal("/account", Items(options, response.Headers.Location!)["returnUrl"]);
    }

    [Fact]
    public async Task Links_only_for_a_signed_in_user()
    {
        using var admin = await Browser.AdminAsync(fixture);
        await using var providers = new IdentityProviders.IdentityProviderTestData(admin);
        var alias = await providers.CreateAsync();
        var options = Offline(alias);
        var (signedIn, userId, _) = await TestData.SignedInUserAsync(fixture, admin);
        using var browser = signedIn;
        using var anonymous = fixture.CreateBrowser();

        var provider = (await browser.GetJson("/api/account/external")).EnumerateArray().Single(p => p.GetProperty("alias").GetString() == alias);

        var linking = await browser.Get(provider.GetProperty("linkUrl").GetString()!);
        var notLinking = await anonymous.Get($"/external/challenge?scheme={alias}&mode=link");

        var items = Items(options, linking.Headers.Location!);
        Assert.Equal("link", items["mode"]);
        Assert.Equal(userId, items["linkTo"]);
        Assert.Equal("signin", Items(options, notLinking.Headers.Location!)["mode"]);
    }

    [Theory]
    [InlineData("/external/challenge")]
    [InlineData("/external/challenge?scheme=missing")]
    public async Task Redirects_to_the_login_page_for_an_unknown_provider(string path)
    {
        using var browser = fixture.CreateBrowser();

        var response = await browser.Get(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login?error=" + Uri.EscapeDataString("Unknown identity provider."), response.Headers.Location?.ToString());
    }
}
