// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Features.Session;

/// <summary>
/// Session Management is off by default: no endpoint, no discovery entry, no cookie and no <c>session_state</c>.
/// </summary>
public class CheckSessionDefaultTests : IDisposable
{
    private const string Category = "Check session endpoint";

    private readonly OidcServerPipeline _pipeline = new();

    public CheckSessionDefaultTests()
    {
        _pipeline.IdentityScopes.Add(new IdentityResources.OpenId());
        _pipeline.Clients.Add(new Client
        {
            ClientId = "client1",
            AllowedGrantTypes = GrantTypes.Code,
            RequireClientSecret = false,
            RequirePkce = false,
            RequireConsent = false,
            AllowedScopes = { "openid" },
            RedirectUris = { "https://client1/callback" },
        });
        _pipeline.Users.Add(new TestUser { SubjectId = "bob", Username = "bob" });
        _pipeline.Initialize();
    }

    public void Dispose()
    {
        _pipeline.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task The_endpoint_answers_404()
    {
        var response = await _pipeline.BackChannelClient.GetAsync(OidcServerPipeline.CheckSessionEndpoint, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Discovery_has_no_check_session_iframe()
    {
        var discovery = await _pipeline.BackChannelClient.GetDiscoveryDocumentAsync(OidcServerPipeline.BaseUrl, TestContext.Current.CancellationToken);

        Assert.False(discovery.IsError, discovery.Error);
        Assert.Null(discovery.CheckSessionIframe);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Signing_in_issues_no_session_cookie_and_no_session_state()
    {
        await _pipeline.LoginAsync("bob");
        _pipeline.BrowserClient.AllowAutoRedirect = false;

        var response = await _pipeline.RequestAuthorizationEndpointAsync(
            clientId: "client1",
            responseType: "code",
            scope: "openid",
            redirectUri: "https://client1/callback",
            state: "123_state",
            nonce: "123_nonce");

        Assert.NotNull(response.Code);
        Assert.Null(response.SessionState);
        Assert.Null(_pipeline.GetSessionCookie());
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task The_identity_token_has_the_session_that_a_logout_notification_names()
    {
        await _pipeline.LoginAsync("bob");
        _pipeline.BrowserClient.AllowAutoRedirect = false;
        var response = await _pipeline.RequestAuthorizationEndpointAsync(
            clientId: "client1",
            responseType: "code",
            scope: "openid",
            redirectUri: "https://client1/callback",
            state: "123_state",
            nonce: "123_nonce");

        var tokens = await _pipeline.BackChannelClient.RequestAuthorizationCodeTokenAsync(new AuthorizationCodeTokenRequest
        {
            Address = OidcServerPipeline.TokenEndpoint,
            ClientId = "client1",
            Code = response.Code!,
            RedirectUri = "https://client1/callback"
        }, TestContext.Current.CancellationToken);

        Assert.False(tokens.IsError, tokens.Error);
        Assert.NotEmpty(new JwtSecurityToken(tokens.IdentityToken).Claims.Single(c => c.Type == "sid").Value);
    }
}
