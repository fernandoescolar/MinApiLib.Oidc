// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Keys;

/// <summary>A server of its own, in memory, whose signing keys a test can change without breaking the tokens of the others.</summary>
public sealed class KeysHost : IAsyncDisposable
{
    public const string JwksPath = "/.well-known/openid-configuration/jwks";

    private readonly WebApplicationFactory<Program> _factory;

    public KeysHost(IdPFixture fixture, params (string Key, string Value)[] settings)
        => _factory = fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("IdP:Storage:Provider", "InMemory")
                .UseSetting("IdP:Seed:Clients:0:ClientId", "machine")
                .UseSetting("IdP:Seed:Clients:0:ClientSecrets:0:Value", "secret".Sha256())
                .UseSetting("IdP:Seed:Clients:0:AllowedGrantTypes:0", "client_credentials")
                .UseSetting("IdP:Seed:Clients:0:AllowedGrantTypes:1", "password")
                .UseSetting("IdP:Seed:Clients:0:AllowResourceOwnerPasswordFlow", "true")
                .UseSetting("IdP:Seed:Clients:0:AllowedScopes:0", "orders.read")
                .UseSetting("IdP:Seed:Clients:0:AllowedScopes:1", "openid");
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(Clock));
        });

    public Setup.TestClock Clock { get; } = new();

    public async Task<HttpClient> AdminAsync()
    {
        var browser = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        browser.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,*/*;q=0.8");
        var response = await Browser.SignInAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await Browser.AddAntiforgeryHeaderAsync(browser, "/admin");
        return browser;
    }

    /// <summary>An application with an access token of the administrator.</summary>
    public async Task<HttpClient> UserAsync()
    {
        var token = await TokenAsync(("grant_type", "password"), ("username", IdPFixture.AdminUserName), ("password", IdPFixture.AdminPassword), ("scope", "openid"));
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>The key that signs a new access token.</summary>
    public async Task<string> SignerAsync()
        => new JsonWebToken(await TokenAsync(("grant_type", "client_credentials"), ("scope", "orders.read"))).Kid;

    private async Task<string> TokenAsync(params (string Name, string Value)[] parameters)
    {
        using var client = _factory.CreateClient();
        var form = parameters.ToDictionary(p => p.Name, p => p.Value);
        form["client_id"] = "machine";
        form["client_secret"] = "secret";
        var response = await client.PostForm("/connect/token", form);
        Assert.True(response.IsSuccessStatusCode, await response.Text());
        return (await response.Json()).GetProperty("access_token").GetString()!;
    }

    public async Task<List<string>> PublishedAsync()
    {
        using var client = _factory.CreateClient();
        return (await client.GetJson(JwksPath)).GetProperty("keys").EnumerateArray().Select(k => k.GetProperty("kid").GetString()!).ToList();
    }

    public static async Task<JsonElement> KeyAsync(HttpClient admin, string id)
        => Assert.Single((await admin.GetJson("/api/admin/keys")).GetProperty("keys").EnumerateArray(), k => k.GetProperty("id").GetString() == id);

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}
