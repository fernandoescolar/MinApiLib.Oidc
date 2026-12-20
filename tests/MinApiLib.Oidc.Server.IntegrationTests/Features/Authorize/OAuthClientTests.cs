// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Features.Authorize;

/// <summary>Clients of plain OAuth: they get access tokens, and never the identity of the user.</summary>
public sealed class OAuthClientTests : IDisposable
{
    // The example of RFC 7636.
    private const string Verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
    private const string Challenge = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";

    private readonly OidcServerPipeline _pipeline = new();
    private readonly Client _client;

    public OAuthClientTests()
    {
        _client = new Client
        {
            ClientId = "oauth",
            ProtocolType = OidcServerConstants.ProtocolTypes.OAuth,
            RequireOAuth21 = true,
            AllowedGrantTypes = [GrantType.AuthorizationCode, GrantType.DeviceFlow],
            RequireClientSecret = false,
            AllowOfflineAccess = true,
            RefreshTokenUsage = TokenUsage.OneTimeOnly,
            AllowedScopes = { "api1" },
            RedirectUris = { "https://oauth/callback" }
        };
        _pipeline.Clients.Add(_client);
        _pipeline.IdentityScopes.Add(new IdentityResources.OpenId());
        _pipeline.IdentityScopes.Add(new IdentityResources.Profile());
        _pipeline.ApiScopes.Add(new ApiScope("api1"));
        _pipeline.Users.Add(new TestUser { SubjectId = "bob", Username = "bob" });
        _pipeline.Initialize();
        _pipeline.BrowserClient.AllowAutoRedirect = false;
    }

    public void Dispose() => _pipeline.Dispose();

    private static string AuthorizeUrl(string scope, string method = "S256", string responseType = "code")
        => $"{OidcServerPipeline.AuthorizeEndpoint}?client_id=oauth&response_type={responseType}&scope={Uri.EscapeDataString(scope)}" +
            $"&redirect_uri={Uri.EscapeDataString("https://oauth/callback")}&state=abc&nonce=n&code_challenge={Challenge}&code_challenge_method={method}";

    private async Task<System.Collections.Specialized.NameValueCollection> AuthorizeAsync(string url)
    {
        var response = await _pipeline.BrowserClient.GetAsync(url, TestContext.Current.CancellationToken);
        return System.Web.HttpUtility.ParseQueryString(response.Headers.Location!.Query);
    }

    /// <summary>The error of a request that the server does not send back to the client.</summary>
    private async Task<string> AuthorizeErrorAsync(string url)
    {
        var response = await _pipeline.BrowserClient.GetAsync(url, TestContext.Current.CancellationToken);
        Assert.StartsWith(OidcServerPipeline.ErrorPage, response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
        await _pipeline.BrowserClient.GetAsync(response.Headers.Location, TestContext.Current.CancellationToken);
        return _pipeline.ErrorMessage.Error;
    }

    private async Task<JsonObject> PostAsync(string url, Dictionary<string, string> form)
    {
        using var content = new FormUrlEncodedContent(form);
        var response = await _pipeline.BackChannelClient.PostAsync(url, content, TestContext.Current.CancellationToken);
        return JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).AsObject();
    }

    private async Task<JsonObject> GetTokensAsync()
    {
        await _pipeline.LoginAsync("bob");
        var code = (await AuthorizeAsync(AuthorizeUrl("api1 offline_access")))["code"];
        Assert.NotNull(code);
        return await PostAsync(OidcServerPipeline.TokenEndpoint, new()
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = "oauth",
            ["code"] = code,
            ["code_verifier"] = Verifier,
            ["redirect_uri"] = "https://oauth/callback"
        });
    }

    [Fact]
    public async Task The_code_flow_gives_an_access_token_and_no_identity_token()
    {
        var tokens = await GetTokensAsync();

        Assert.NotNull(tokens["access_token"]);
        Assert.NotNull(tokens["refresh_token"]);
        Assert.Null(tokens["id_token"]);
    }

    [Fact]
    public async Task The_access_token_does_not_open_the_user_info()
    {
        var tokens = await GetTokensAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, OidcServerPipeline.UserInfoEndpoint);
        request.Headers.Authorization = new("Bearer", tokens["access_token"].ToString());

        var response = await _pipeline.BackChannelClient.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("openid api1")]
    [InlineData("profile api1")]
    public async Task The_scopes_of_identity_are_refused(string scope)
    {
        await _pipeline.LoginAsync("bob");
        _client.AllowedScopes.Add("profile");

        Assert.Equal("invalid_scope", await AuthorizeErrorAsync(AuthorizeUrl(scope)));
    }

    [Fact]
    public async Task The_device_flow_works_without_asking_for_scopes()
    {
        var response = await PostAsync(OidcServerPipeline.DeviceAuthorization, new() { ["client_id"] = "oauth" });

        Assert.NotNull(response["device_code"]);
    }

    [Fact]
    public async Task Plain_pkce_is_refused()
    {
        await _pipeline.LoginAsync("bob");

        Assert.Equal("invalid_request", await AuthorizeErrorAsync(AuthorizeUrl("api1", method: "plain")));
    }

    public static TheoryData<string, Action<Client>> InvalidConfigurations => new()
    {
        { "openid", c => c.AllowedScopes.Add("openid") },
        { "hybrid flow", c => { c.RequireOAuth21 = false; c.AllowedGrantTypes = GrantTypes.Hybrid; } },
        { "implicit and password", c => { c.AllowedGrantTypes = GrantTypes.Implicit; c.AllowImplicitFlow = true; } },
        { "implicit and password", c => { c.AllowedGrantTypes = GrantTypes.ResourceOwnerPassword; c.AllowResourceOwnerPasswordFlow = true; } },
        { "through the browser", c => c.AllowAccessTokensViaBrowser = true },
        { "PKCE", c => c.RequirePkce = false },
        { "PKCE", c => c.AllowPlainTextPkce = true },
        { "refresh tokens", c => c.RefreshTokenUsage = TokenUsage.ReUse }
    };

    [Theory]
    [MemberData(nameof(InvalidConfigurations), DisableDiscoveryEnumeration = true)]
    public async Task A_configuration_that_the_protocol_does_not_allow_is_not_valid(string message, Action<Client> change)
    {
        var validator = new DefaultClientConfigurationValidator(new OidcServerOptions());
        var valid = new ClientConfigurationValidationContext(_client);
        await validator.ValidateAsync(valid);
        Assert.True(valid.IsValid, valid.ErrorMessage);

        change(_client);
        var context = new ClientConfigurationValidationContext(_client);
        await validator.ValidateAsync(context);

        Assert.False(context.IsValid);
        Assert.Contains(message, context.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_openid_connect_client_can_be_held_to_oauth_2_1_too()
    {
        _client.ProtocolType = OidcServerConstants.ProtocolTypes.OpenIdConnect;
        _client.AllowedScopes.Add("openid");
        var validator = new DefaultClientConfigurationValidator(new OidcServerOptions());

        var context = new ClientConfigurationValidationContext(_client);
        await validator.ValidateAsync(context);
        Assert.True(context.IsValid, context.ErrorMessage);

        _client.RequirePkce = false;
        context = new ClientConfigurationValidationContext(_client);
        await validator.ValidateAsync(context);
        Assert.False(context.IsValid);
    }
}
