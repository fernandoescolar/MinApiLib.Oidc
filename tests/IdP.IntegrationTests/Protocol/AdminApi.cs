// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Protocol;

/// <summary>The administration API, with the session of an administrator.</summary>
public sealed class AdminApi : IDisposable
{
    private readonly IdPInstallation _idp;
    private readonly Browser _browser;
    private readonly BrowserPage _console;

    private AdminApi(IdPInstallation idp, Browser browser, BrowserPage console) => (_idp, _browser, _console) = (idp, browser, console);

    public static async Task<AdminApi> SignInAsync(IdPInstallation idp, string userName, string password)
    {
        var browser = idp.OpenBrowser();
        await browser.SignInAsync(new(string.Empty, userName, password));
        var console = await browser.OpenAsync("/admin");
        return new(idp, browser, console.Is("admin"));
    }

    public static string NewName(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..8];

    public async Task<OAuthResponse> GetAsync(string path) => (await _browser.CallAsync(_console, HttpMethod.Get, "/api/admin/" + path)).Succeeded();

    public async Task<OAuthResponse> PostAsync(string path, object body) => (await _browser.CallAsync(_console, HttpMethod.Post, "/api/admin/" + path, body)).Succeeded();

    public async Task<OAuthResponse> PutAsync(string path, object body) => (await _browser.CallAsync(_console, HttpMethod.Put, "/api/admin/" + path, body)).Succeeded();

    public async Task<OAuthResponse> DeleteAsync(string path) => (await _browser.CallAsync(_console, HttpMethod.Delete, "/api/admin/" + path)).Succeeded();

    /// <summary>Creates a client for those grants. It can ask for the standard scopes and <c>orders.read</c>, unless the settings say other.</summary>
    public async Task<OidcClient> CreateClientAsync(string[] grantTypes, object? settings = null)
    {
        var body = new JsonObject
        {
            ["clientId"] = NewName("client"),
            ["clientName"] = "Test client",
            ["allowedGrantTypes"] = JsonSerializer.SerializeToNode(grantTypes),
            ["allowedScopes"] = new JsonArray("openid", "profile", "email", "phone", "roles", "orders.read")
        };
        if (grantTypes.Any(g => g is "authorization_code" or "implicit" or "hybrid"))
        {
            body["redirectUris"] = new JsonArray(OidcClient.RedirectUri);
        }

        foreach (var (name, value) in JsonSerializer.SerializeToNode(settings ?? new { })!.AsObject())
        {
            body[name] = value?.DeepClone();
        }

        var created = await PostAsync("clients", body);
        return new(_idp, body["clientId"]!.ToString(), created.Value("clientSecret") is { Length: > 0 } secret ? secret : null);
    }

    public async Task<TestUser> CreateUserAsync(object? settings = null)
    {
        var userName = NewName("user");
        const string Password = "Test-123456";
        var body = new JsonObject { ["userName"] = userName, ["email"] = userName + "@example.test", ["password"] = Password };
        foreach (var (name, value) in JsonSerializer.SerializeToNode(settings ?? new { })!.AsObject())
        {
            body[name] = value?.DeepClone();
        }

        return new((await PostAsync("users", body)).Value("id")!, userName, Password);
    }

    public async Task<string> CreateGroupAsync(string name, params string[] roles) => (await PostAsync("groups", new { name, roles })).Value("id")!;

    public void Dispose() => _browser.Dispose();
}
