// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Pipeline;

/// <summary>
/// The check session cookie and the logout notifications, kept by the authentication service and the protocol
/// endpoints: a sign-out from any page of the host ends the session once.
/// </summary>
public class SessionCookieTests : IDisposable
{
    private const string Category = "Session cookie";
    private const string SignOutTwicePath = "/signout-twice";

    private readonly OidcServerPipeline _pipeline = new();
    private int _backChannelNotifications;

    public SessionCookieTests()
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
            BackChannelLogoutUri = "https://client1/signout",
        });
        _pipeline.Users.Add(new TestUser { SubjectId = "bob", Username = "bob" });

        _pipeline.OnPostConfigure += app => app.Map(SignOutTwicePath, path => path.Run(async context =>
        {
            await context.SignOutAsync();
            await context.SignOutAsync();
        }));
        _pipeline.BackChannelMessageHandler.OnInvoke = _ =>
        {
            Interlocked.Increment(ref _backChannelNotifications);
            return Task.CompletedTask;
        };

        _pipeline.Initialize();
        _pipeline.Options.Endpoints.EnableCheckSessionEndpoint = true;
    }

    public void Dispose()
    {
        _pipeline.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Signing_out_from_a_host_page_removes_the_session_cookie()
    {
        await SignInToClientAsync();
        Assert.NotNull(_pipeline.GetSessionCookie());

        await _pipeline.BrowserClient.GetAsync(OidcServerPipeline.BaseUrl + Constants.UIConstants.DefaultRoutePaths.Logout, TestContext.Current.CancellationToken);

        Assert.Null(_pipeline.GetSessionCookie());
        Assert.Equal(1, _backChannelNotifications);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Signing_out_twice_in_a_request_notifies_the_clients_once()
    {
        await SignInToClientAsync();

        await _pipeline.BrowserClient.GetAsync(OidcServerPipeline.BaseUrl + SignOutTwicePath, TestContext.Current.CancellationToken);

        Assert.Null(_pipeline.GetSessionCookie());
        Assert.Equal(1, _backChannelNotifications);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task A_protocol_endpoint_removes_the_session_cookie_when_the_authentication_cookie_is_gone()
    {
        await SignInToClientAsync();
        _pipeline.RemoveLoginCookie();

        await _pipeline.BrowserClient.GetAsync(OidcServerPipeline.CheckSessionEndpoint, TestContext.Current.CancellationToken);

        Assert.Null(_pipeline.GetSessionCookie());
        Assert.Equal(0, _backChannelNotifications);
    }

    private async Task SignInToClientAsync()
    {
        await _pipeline.LoginAsync("bob");
        _pipeline.BrowserClient.AllowAutoRedirect = false;
        await _pipeline.RequestAuthorizationEndpointAsync(
            clientId: "client1",
            responseType: "code",
            scope: "openid",
            redirectUri: "https://client1/callback",
            state: "123_state",
            nonce: "123_nonce");
    }
}
