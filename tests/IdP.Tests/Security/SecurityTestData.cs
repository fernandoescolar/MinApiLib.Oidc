// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Security;

/// <summary>What an attacker, or the victim, has in the security tests: tokens of an application, administrators, SCIM clients.</summary>
internal static class SecurityTestData
{
    public const string AdminScope = "OidcServerApi";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public sealed record Tokens(string ClientId, string ClientSecret, string AccessToken, string? RefreshToken);

    /// <summary>The user of the browser signs in to a new application, which gets its tokens.</summary>
    public static async Task<Tokens> TokensAsync(IdPFixture fixture, HttpClient admin, HttpClient browser, string scope = "openid profile email roles OidcServerApi offline_access")
    {
        var clientId = Features.TestData.NewName("app");
        var created = await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            allowedGrantTypes = new[] { "authorization_code" },
            redirectUris = new[] { Features.FlowTestData.RedirectUri },
            allowedScopes = scope.Split(' ').Where(s => s != "offline_access"),
            allowOfflineAccess = true
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var secret = (await created.Json()).GetProperty("clientSecret").GetString()!;

        var verifier = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var authorize = await browser.Get("/connect/authorize?client_id=" + clientId + "&redirect_uri=" + Uri.EscapeDataString(Features.FlowTestData.RedirectUri)
            + "&response_type=code&scope=" + Uri.EscapeDataString(scope) + "&state=s&nonce=n&code_challenge=" + challenge + "&code_challenge_method=S256");
        Assert.Equal(HttpStatusCode.Redirect, authorize.StatusCode);
        var code = System.Web.HttpUtility.ParseQueryString(authorize.Headers.Location!.Query)["code"];
        Assert.NotNull(code);

        using var client = fixture.Factory.CreateClient();
        var response = await client.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = Features.FlowTestData.RedirectUri,
            ["client_id"] = clientId,
            ["client_secret"] = secret,
            ["code_verifier"] = verifier
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        return new(clientId, secret, body.GetProperty("access_token").GetString()!, body.TryGetProperty("refresh_token", out var refresh) ? refresh.GetString() : null);
    }

    public static async Task<HttpResponseMessage> RefreshAsync(IdPFixture fixture, Tokens tokens)
    {
        using var client = fixture.Factory.CreateClient();
        return await client.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = tokens.RefreshToken!,
            ["client_id"] = tokens.ClientId,
            ["client_secret"] = tokens.ClientSecret
        });
    }

    /// <summary>A client of the APIs with a bearer token.</summary>
    public static HttpClient Bearer(IdPFixture fixture, string token)
    {
        var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>The payload of a JWT, without validating it.</summary>
    public static JsonElement Claims(string jwt) => JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(jwt.Split('.')[1])).RootElement;

    /// <summary>Another administrator than the one of the tests, signed in, with the antiforgery header.</summary>
    public static async Task<(HttpClient Browser, string Id, string UserName)> AdministratorAsync(IdPFixture fixture, HttpClient admin)
    {
        var userName = Features.TestData.NewName("boss");
        var id = await Features.TestData.CreateUserAsync(admin, userName);
        await SetRolesAsync(admin, id, "admin");
        var browser = fixture.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(browser, userName, Features.TestData.Password)).StatusCode);
        await Browser.AddAntiforgeryHeaderAsync(browser, "/admin");
        Assert.Equal(HttpStatusCode.OK, (await browser.Get("/api/admin/users")).StatusCode);
        return (browser, id, userName);
    }

    public static async Task SetRolesAsync(HttpClient admin, string userId, params string[] roles)
        => Assert.Equal(HttpStatusCode.OK, (await admin.PutJson($"/api/admin/users/{userId}", new { roles })).StatusCode);

    /// <summary>A group whose members are administrators; answers its id.</summary>
    public static async Task<string> AdministratorsGroupAsync(HttpClient admin)
    {
        var created = await admin.PostJson("/api/admin/groups", new { name = Features.TestData.NewName("admins"), roles = new[] { "admin" } });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Json()).GetProperty("id").GetString()!;
    }

    /// <summary>A provisioning system, with a SCIM token of the administration console.</summary>
    public static async Task<HttpClient> ScimAsync(IdPFixture fixture, HttpClient admin)
    {
        var created = await admin.PostJson("/api/admin/scim/tokens", new { name = Features.TestData.NewName("scim") });
        return Bearer(fixture, (await created.Json()).GetProperty("value").GetString()!);
    }

    public static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));
        if (method is "POST" or "PUT" or "PATCH")
        {
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        }

        return client.SendAsync(request, Ct);
    }
}
