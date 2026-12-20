// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features;

/// <summary>OpenID Connect clients and the requests they make, for the consent, device and application slices.</summary>
internal static class FlowTestData
{
    public const string RedirectUri = "https://client.example.com/cb";
    public const string DeviceGrantType = "urn:ietf:params:oauth:grant-type:device_code";

    /// <summary>A PKCE challenge: the tests never redeem the code, so any well-formed value will do.</summary>
    private const string CodeChallenge = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";

    /// <summary>A code flow client that asks the user for consent; answers its id.</summary>
    public static async Task<string> CreateConsentClientAsync(HttpClient admin, string clientName = "Consent test")
    {
        var clientId = TestData.NewName("consent");
        var created = await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            clientName,
            allowedGrantTypes = new[] { "authorization_code" },
            redirectUris = new[] { RedirectUri },
            allowedScopes = new[] { "openid", "profile", "orders.read" },
            requireConsent = true,
            allowRememberConsent = true
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return clientId;
    }

    public static string AuthorizeUrl(string clientId, string scope = "openid profile orders.read")
        => "/connect/authorize?client_id=" + clientId + "&redirect_uri=" + Uri.EscapeDataString(RedirectUri)
            + "&response_type=code&scope=" + Uri.EscapeDataString(scope) + "&state=xyz&nonce=n-1&code_challenge=" + CodeChallenge + "&code_challenge_method=S256";

    /// <summary>Asks the authorize endpoint with a signed-in browser; answers the return URL it gives to the consent page.</summary>
    public static async Task<string> ConsentReturnUrlAsync(HttpClient browser, string clientId, string scope = "openid profile orders.read")
    {
        var authorize = await browser.Get(AuthorizeUrl(clientId, scope));
        Assert.Equal(HttpStatusCode.Redirect, authorize.StatusCode);
        var location = authorize.Headers.Location!;
        var absolute = location.IsAbsoluteUri ? location : new Uri(new Uri("http://localhost"), location);
        Assert.Equal("/consent", absolute.AbsolutePath);
        return System.Web.HttpUtility.ParseQueryString(absolute.Query)["returnUrl"]!;
    }

    public static string ConsentPath(string returnUrl) => "/consent?returnUrl=" + Uri.EscapeDataString(returnUrl);

    /// <summary>Posts the consent form for the return URL; the scopes are the boxes ticked.</summary>
    public static async Task<HttpResponseMessage> PostConsentAsync(HttpClient browser, string returnUrl, string button, bool remember, params string[] scopes)
    {
        var antiforgery = await AccountTestData.AntiforgeryFieldAsync(browser, ConsentPath(returnUrl));
        var form = new List<KeyValuePair<string, string>> { antiforgery, new("returnUrl", returnUrl), new("button", button), new("remember", remember ? "true" : "false") };
        form.AddRange(scopes.Select(s => new KeyValuePair<string, string>("scopes", s)));
        return await browser.PostFormPairs("/consent", form);
    }

    /// <summary>The whole consent: the user allows the client, remembering it, and the authorize request goes on to the client.</summary>
    public static async Task GrantRememberedConsentAsync(HttpClient browser, string clientId)
    {
        var returnUrl = await ConsentReturnUrlAsync(browser, clientId);
        var consent = await PostConsentAsync(browser, returnUrl, "allow", remember: true, "openid", "profile", "orders.read");
        Assert.Equal(HttpStatusCode.Redirect, consent.StatusCode);

        var callback = await browser.Get(consent.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.StartsWith(RedirectUri + "?code=", callback.Headers.Location!.ToString(), StringComparison.Ordinal);
    }

    /// <summary>A public client of the device flow; answers its id.</summary>
    public static async Task<string> CreateDeviceClientAsync(HttpClient admin, string clientName = "Device test")
    {
        var clientId = TestData.NewName("device");
        var created = await admin.PostJson("/api/admin/clients", new
        {
            clientId,
            clientName,
            allowedGrantTypes = new[] { DeviceGrantType },
            requireClientSecret = false,
            allowedScopes = new[] { "openid", "profile", "orders.read" }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return clientId;
    }

    /// <summary>The device asks for a code; answers the user code and the device code.</summary>
    public static async Task<(string UserCode, string DeviceCode)> StartDeviceFlowAsync(IdPFixture fixture, string clientId, string scope = "openid profile orders.read")
    {
        using var device = fixture.Factory.CreateClient();
        var response = await device.PostForm("/connect/deviceauthorization", new Dictionary<string, string> { ["client_id"] = clientId, ["scope"] = scope });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        return (body.GetProperty("user_code").GetString()!, body.GetProperty("device_code").GetString()!);
    }

    /// <summary>The device polls the token endpoint; answers the OAuth error, or null when it got its tokens.</summary>
    public static async Task<string?> PollDeviceTokenAsync(IdPFixture fixture, string clientId, string deviceCode)
    {
        using var device = fixture.Factory.CreateClient();
        var response = await device.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = DeviceGrantType,
            ["client_id"] = clientId,
            ["device_code"] = deviceCode
        });
        var body = await response.Json();
        return response.IsSuccessStatusCode ? null : body.GetProperty("error").GetString();
    }

    /// <summary>A persisted grant of the user, stored as the server would (a refresh token, a consent...).</summary>
    public static async Task<string> StoreGrantAsync(IdPFixture fixture, string subjectId, string clientId, string type = "refresh_token", string? sessionId = null)
    {
        var key = Guid.NewGuid().ToString("N");
        var store = fixture.Factory.Services.GetRequiredService<MinApiLib.Oidc.Server.Core.Stores.IPersistedGrantStore>();
        await store.StoreAsync(new MinApiLib.Oidc.Server.Core.Models.PersistedGrant
        {
            Key = key,
            Type = type,
            SubjectId = subjectId,
            SessionId = sessionId,
            ClientId = clientId,
            Description = "Test grant",
            CreationTime = DateTime.UtcNow,
            Expiration = DateTime.UtcNow.AddHours(1),
            Data = "{}"
        });

        // Refresh tokens and consents are written in batches, and the admin API lists the grants from MongoDB:
        // wait until the batch is written, as an administrator would see it a second later.
        var grants = fixture.Factory.Services.GetRequiredService<MinApiLib.Oidc.Server.MongoDB.OidcServerMongoContext>().PersistedGrants;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        while (await grants.CountDocumentsAsync(g => g.Id == key, cancellationToken: timeout.Token) == 0)
        {
            await Task.Delay(20, timeout.Token);
        }

        return key;
    }
}
