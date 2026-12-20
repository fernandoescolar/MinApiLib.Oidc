// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Pipeline;

/// <summary>
/// The authorize and token endpoints raise <see cref="TokenIssuedSuccessEvent"/> and <see cref="TokenIssuedFailureEvent"/>.
/// </summary>
public class TokenIssuedEventsTests : IDisposable
{
    private const string Category = "Token issued events";
    private const string RedirectUri = "https://client1/callback";

    private readonly OidcServerPipeline _pipeline = new();
    private readonly CapturingEventSink _sink = new();

    public TokenIssuedEventsTests()
    {
        _pipeline.Clients.Add(new Client
        {
            ClientId = "client1",
            ClientName = "Client One",
            AllowedGrantTypes = GrantTypes.Code,
            RequireClientSecret = false,
            RequirePkce = false,
            RequireConsent = false,
            AllowedScopes = { "openid", "api" },
            RedirectUris = { RedirectUri },
        });
        _pipeline.Clients.Add(new Client
        {
            ClientId = "service",
            ClientName = "Service",
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            ClientSecrets = { new Secret("secret".Sha256()) },
            AllowedScopes = { "api" },
        });
        _pipeline.IdentityScopes.Add(new IdentityResources.OpenId());
        _pipeline.ApiScopes.Add(new ApiScope("api"));
        _pipeline.Users.Add(new TestUser { SubjectId = "bob", Username = "bob" });

        _pipeline.OnPostConfigureServices += services => services.AddSingleton<IEventSink>(_sink);

        _pipeline.Initialize();
    }

    public void Dispose()
    {
        _pipeline.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Token_endpoint_success_raises_TokenIssuedSuccessEvent()
    {
        var response = await RequestClientCredentialsAsync("api");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var issued = Assert.Single(_sink.Events.OfType<TokenIssuedSuccessEvent>());
        Assert.Equal("service", issued.ClientId);
        Assert.Equal("Service", issued.ClientName);
        Assert.Equal(EndpointNames.Token, issued.Endpoint);
        Assert.Equal(OidcConstants.GrantTypes.ClientCredentials, issued.GrantType);
        Assert.Equal("api", issued.Scopes);
        Assert.Null(issued.SubjectId);
        var token = Assert.Single(issued.Tokens);
        Assert.Equal(OidcConstants.TokenTypes.AccessToken, token.TokenType);
        Assert.Empty(_sink.Events.OfType<TokenIssuedFailureEvent>());
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Token_endpoint_failure_raises_TokenIssuedFailureEvent()
    {
        var response = await RequestClientCredentialsAsync("unknown");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var failed = Assert.Single(_sink.Events.OfType<TokenIssuedFailureEvent>());
        Assert.Equal("service", failed.ClientId);
        Assert.Equal(EndpointNames.Token, failed.Endpoint);
        Assert.Equal(OidcConstants.GrantTypes.ClientCredentials, failed.GrantType);
        Assert.Equal(OidcConstants.TokenErrors.InvalidScope, failed.Error);
        Assert.Empty(_sink.Events.OfType<TokenIssuedSuccessEvent>());
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Authorize_success_raises_TokenIssuedSuccessEvent()
    {
        await _pipeline.LoginAsync("bob");
        _pipeline.BrowserClient.AllowAutoRedirect = false;

        await _pipeline.BrowserClient.GetAsync(CreateAuthorizeUrl(), TestContext.Current.CancellationToken);

        var issued = Assert.Single(_sink.Events.OfType<TokenIssuedSuccessEvent>());
        Assert.Equal("client1", issued.ClientId);
        Assert.Equal("Client One", issued.ClientName);
        Assert.Equal(EndpointNames.Authorize, issued.Endpoint);
        Assert.Equal(RedirectUri, issued.RedirectUri);
        Assert.Equal("bob", issued.SubjectId);
        Assert.Equal("openid api", issued.Scopes);
        Assert.Equal(GrantType.AuthorizationCode, issued.GrantType);
        var token = Assert.Single(issued.Tokens);
        Assert.Equal(OidcConstants.ResponseTypes.Code, token.TokenType);
        Assert.Empty(_sink.Events.OfType<TokenIssuedFailureEvent>());
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Authorize_failure_raises_TokenIssuedFailureEvent()
    {
        // prompt=none without a signed-in user is a validated request that fails with login_required.
        _pipeline.BrowserClient.AllowAutoRedirect = false;

        await _pipeline.BrowserClient.GetAsync(CreateAuthorizeUrl(prompt: OidcConstants.PromptModes.None), TestContext.Current.CancellationToken);

        var failed = Assert.Single(_sink.Events.OfType<TokenIssuedFailureEvent>());
        Assert.Equal("client1", failed.ClientId);
        Assert.Equal("Client One", failed.ClientName);
        Assert.Equal(EndpointNames.Authorize, failed.Endpoint);
        Assert.Equal(RedirectUri, failed.RedirectUri);
        Assert.Equal("openid api", failed.Scopes);
        Assert.Null(failed.SubjectId);
        Assert.Equal(OidcConstants.AuthorizeErrors.LoginRequired, failed.Error);
        Assert.Empty(_sink.Events.OfType<TokenIssuedSuccessEvent>());
    }

    private string CreateAuthorizeUrl(string prompt = null)
    {
        var url = _pipeline.CreateAuthorizeUrl(
            clientId: "client1",
            responseType: "code",
            scope: "openid api",
            redirectUri: RedirectUri,
            state: "state",
            nonce: "nonce");

        return prompt == null ? url : url + "&prompt=" + prompt;
    }

    private Task<HttpResponseMessage> RequestClientCredentialsAsync(string scope)
        => _pipeline.BackChannelClient.PostAsync(OidcServerPipeline.TokenEndpoint, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = OidcConstants.GrantTypes.ClientCredentials,
            ["client_id"] = "service",
            ["client_secret"] = "secret",
            ["scope"] = scope,
        }), TestContext.Current.CancellationToken);

    private sealed class CapturingEventSink : IEventSink
    {
        public List<Event> Events { get; } = [];

        public Task PersistAsync(Event evt)
        {
            lock (Events)
            {
                Events.Add(evt);
            }

            return Task.CompletedTask;
        }
    }
}
