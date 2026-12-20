// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

#nullable enable


namespace MinApiLib.Oidc.Server.IntegrationTests.Clients;

/// <summary>
/// Token exchange (RFC 8693) at the token endpoint. The subject and actor tokens are obtained from the same server:
/// user tokens through the <c>custom</c> extension grant, client tokens through client credentials.
/// </summary>
public class TokenExchangeClient : IDisposable
{
    private const string TokenEndpoint = "https://server/connect/token";
    private const string DiscoveryEndpoint = "https://server/.well-known/openid-configuration";
    private const string TokenExchangeGrant = "urn:ietf:params:oauth:grant-type:token-exchange";
    private const string AccessTokenType = "urn:ietf:params:oauth:token-type:access_token";
    private const string IdTokenType = "urn:ietf:params:oauth:token-type:id_token";
    private const string JwtType = "urn:ietf:params:oauth:token-type:jwt";

    private readonly HttpClient _client;
    private readonly IHost _host;

    public void Dispose()
    {
        _client.Dispose();
        _host.Dispose();
        GC.SuppressFinalize(this);
    }

    public TokenExchangeClient()
    {
        _host = new HostBuilder()
            .ConfigureWebHost(webHost => webHost
                .UseTestServer()
                .UseStartup<Startup>())
            .Start();
        var server = _host.GetTestServer();

        _client = server.CreateClient();
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private async Task<string> GetUserTokenAsync(string scope = "api1", string? mayAct = null)
    {
        var request = new TokenRequest
        {
            Address = TokenEndpoint,
            GrantType = "custom",
            ClientId = "client.custom",
            ClientSecret = "secret",
            Parameters = { { "custom_credential", "valid" }, { "scope", scope } }
        };

        if (mayAct != null)
        {
            request.Parameters.Add("may_act", mayAct);
        }

        var response = await _client.RequestTokenAsync(request, TestContext.Current.CancellationToken);
        Assert.False(response.IsError, response.Raw);
        return response.AccessToken!;
    }

    private async Task<string> GetClientTokenAsync(string clientId = "client", string scope = "api1")
    {
        var response = await _client.RequestClientCredentialsTokenAsync(new ClientCredentialsTokenRequest
        {
            Address = TokenEndpoint,
            ClientId = clientId,
            ClientSecret = "secret",
            Scope = scope
        }, TestContext.Current.CancellationToken);
        Assert.False(response.IsError, response.Raw);
        return response.AccessToken!;
    }

    private async Task<string> GetIdentityTokenAsync()
    {
        var initial = await _client.RequestTokenAsync(new TokenRequest
        {
            Address = TokenEndpoint,
            GrantType = "custom",
            ClientId = "client.refreshtoken",
            ClientSecret = "secret",
            Parameters = { { "scope", "openid api1 offline_access" }, { "custom_credential", "valid" } }
        }, TestContext.Current.CancellationToken);
        Assert.False(initial.IsError, initial.Raw);

        var refreshed = await _client.RequestRefreshTokenAsync(new RefreshTokenRequest
        {
            Address = TokenEndpoint,
            ClientId = "client.refreshtoken",
            ClientSecret = "secret",
            RefreshToken = initial.RefreshToken!
        }, TestContext.Current.CancellationToken);
        Assert.False(refreshed.IsError, refreshed.Raw);
        Assert.NotNull(refreshed.IdentityToken);
        return refreshed.IdentityToken!;
    }

    private Task<TokenResponse> ExchangeAsync(string subjectToken, string subjectTokenType = AccessTokenType, string? scope = "api2", string clientId = "client.tokenexchange", params (string Name, string Value)[] extra)
    {
        var request = new TokenRequest
        {
            Address = TokenEndpoint,
            GrantType = TokenExchangeGrant,
            ClientId = clientId,
            ClientSecret = "secret",
            Parameters =
            {
                { "subject_token", subjectToken },
                { "subject_token_type", subjectTokenType }
            }
        };

        if (scope != null)
        {
            request.Parameters.Add("scope", scope);
        }

        foreach (var (name, value) in extra)
        {
            request.Parameters.Add(name, value);
        }

        return _client.RequestTokenAsync(request, TestContext.Current.CancellationToken);
    }

    private static JsonObject GetPayload(string jwt)
    {
        var token = jwt.Split('.').Skip(1).Take(1).First();
        var jsonString = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(token));
        return JsonNode.Parse(jsonString)!.AsObject();
    }

    private static IEnumerable<string> Strings(JsonNode? node)
        => node is JsonArray array ? array.Select(x => x!.GetValue<string>()) : [node!.GetValue<string>()];

    // -------------------------------------------------------------------------
    // Impersonation
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Exchanging_a_user_access_token_should_issue_a_token_for_the_user()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken);

        Assert.False(response.IsError, response.Raw);
        Assert.Equal(HttpStatusCode.OK, response.HttpStatusCode);
        Assert.Equal("Bearer", response.TokenType);
        Assert.Equal(AccessTokenType, response.IssuedTokenType);
        Assert.Equal("api2", response.Scope);
        Assert.Null(response.RefreshToken);
        Assert.Null(response.IdentityToken);
        Assert.Equal(3600, response.ExpiresIn);

        var payload = GetPayload(response.AccessToken!);

        Assert.Equal("https://idsvr4", payload["iss"]!.GetValue<string>());
        Assert.Equal("client.tokenexchange", payload["client_id"]!.GetValue<string>());
        Assert.Equal("818727", payload["sub"]!.GetValue<string>());
        Assert.Equal("local", payload["idp"]!.GetValue<string>());
        Assert.Equal(["custom"], Strings(payload["amr"]));
        Assert.Equal(["api"], Strings(payload["aud"]));
        Assert.Equal(["api2"], Strings(payload["scope"]));
        Assert.Contains("auth_time", payload.Select(x => x.Key));
        Assert.DoesNotContain("act", payload.Select(x => x.Key));
    }

    [Fact]
    public async Task Exchanging_a_token_should_keep_the_auth_time_of_the_subject_token()
    {
        var subjectToken = await GetUserTokenAsync();
        var subjectPayload = GetPayload(subjectToken);

        var response = await ExchangeAsync(subjectToken);

        Assert.False(response.IsError, response.Raw);
        var payload = GetPayload(response.AccessToken!);
        Assert.Equal(subjectPayload["auth_time"]!.GetValue<long>(), payload["auth_time"]!.GetValue<long>());
    }

    [Fact]
    public async Task Exchanging_without_scope_should_use_the_client_scopes_without_offline_access()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, scope: null);

        Assert.False(response.IsError, response.Raw);
        Assert.Null(response.RefreshToken);
        Assert.Equivalent(new[] { "openid", "api1", "api2", "other_api" }, response.Scope!.Split(' '), strict: true);
    }

    [Fact]
    public async Task Exchanging_a_jwt_subject_token_type_should_succeed()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, subjectTokenType: JwtType);

        Assert.False(response.IsError, response.Raw);
        Assert.Equal("818727", GetPayload(response.AccessToken!)["sub"]!.GetValue<string>());
    }

    [Fact]
    public async Task Exchanging_an_identity_token_should_issue_a_token_for_the_user()
    {
        var idToken = await GetIdentityTokenAsync();

        var response = await ExchangeAsync(idToken, subjectTokenType: IdTokenType);

        Assert.False(response.IsError, response.Raw);
        var payload = GetPayload(response.AccessToken!);
        Assert.Equal("818727", payload["sub"]!.GetValue<string>());
        Assert.Equal("client.tokenexchange", payload["client_id"]!.GetValue<string>());
        Assert.Equal(["api2"], Strings(payload["scope"]));
    }

    [Fact]
    public async Task Exchanging_a_client_token_should_issue_a_token_without_subject()
    {
        var subjectToken = await GetClientTokenAsync();

        var response = await ExchangeAsync(subjectToken);

        Assert.False(response.IsError, response.Raw);
        var payload = GetPayload(response.AccessToken!);
        Assert.DoesNotContain("sub", payload.Select(x => x.Key));
        Assert.Equal("client.tokenexchange", payload["client_id"]!.GetValue<string>());
    }

    [Fact]
    public async Task Exchanging_a_client_token_for_identity_scopes_should_fail()
    {
        var subjectToken = await GetClientTokenAsync();

        var response = await ExchangeAsync(subjectToken, scope: "openid api2");

        Assert.True(response.IsError);
        Assert.Equal("invalid_scope", response.Error);
    }

    [Fact]
    public async Task Exchanged_token_should_be_usable_as_subject_token_again()
    {
        var first = await ExchangeAsync(await GetUserTokenAsync());
        Assert.False(first.IsError, first.Raw);

        var second = await ExchangeAsync(first.AccessToken!, scope: "api1");

        Assert.False(second.IsError, second.Raw);
        Assert.Equal("818727", GetPayload(second.AccessToken!)["sub"]!.GetValue<string>());
    }

    // -------------------------------------------------------------------------
    // Delegation
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Exchanging_with_an_actor_token_should_add_the_act_claim()
    {
        var subjectToken = await GetUserTokenAsync();
        var actorToken = await GetClientTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("actor_token", actorToken), ("actor_token_type", AccessTokenType)]);

        Assert.False(response.IsError, response.Raw);
        var payload = GetPayload(response.AccessToken!);
        Assert.Equal("818727", payload["sub"]!.GetValue<string>());

        var act = payload["act"]!.AsObject();
        Assert.Equal("client", act["client_id"]!.GetValue<string>());
        Assert.DoesNotContain("sub", act.Select(x => x.Key));
        Assert.DoesNotContain("act", act.Select(x => x.Key));
    }

    [Fact]
    public async Task Exchanging_with_a_user_actor_token_should_name_the_actor_subject()
    {
        var subjectToken = await GetClientTokenAsync();
        var actorToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("actor_token", actorToken), ("actor_token_type", AccessTokenType)]);

        Assert.False(response.IsError, response.Raw);
        var act = GetPayload(response.AccessToken!)["act"]!.AsObject();
        Assert.Equal("818727", act["sub"]!.GetValue<string>());
        Assert.Equal("client.custom", act["client_id"]!.GetValue<string>());
    }

    [Fact]
    public async Task Exchanging_a_delegated_token_again_should_nest_the_previous_actor()
    {
        var subjectToken = await GetUserTokenAsync();
        var firstActor = await GetClientTokenAsync();

        var first = await ExchangeAsync(subjectToken, extra: [("actor_token", firstActor), ("actor_token_type", AccessTokenType)]);
        Assert.False(first.IsError, first.Raw);

        var secondActor = await GetClientTokenAsync("client.cnf");
        var second = await ExchangeAsync(first.AccessToken!, scope: "api1", extra: [("actor_token", secondActor), ("actor_token_type", AccessTokenType)]);

        Assert.False(second.IsError, second.Raw);
        var act = GetPayload(second.AccessToken!)["act"]!.AsObject();
        Assert.Equal("client.cnf", act["client_id"]!.GetValue<string>());
        Assert.Equal("client", act["act"]!["client_id"]!.GetValue<string>());
    }

    [Fact]
    public async Task Actor_token_without_type_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();
        var actorToken = await GetClientTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("actor_token", actorToken)]);

        Assert.True(response.IsError);
        Assert.Equal("invalid_request", response.Error);
    }

    [Fact]
    public async Task Actor_token_type_without_token_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("actor_token_type", AccessTokenType)]);

        Assert.True(response.IsError);
        Assert.Equal("invalid_request", response.Error);
    }

    [Fact]
    public async Task Unsupported_actor_token_type_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();
        var actorToken = await GetClientTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("actor_token", actorToken), ("actor_token_type", IdTokenType)]);

        Assert.True(response.IsError);
        Assert.Equal("invalid_request", response.Error);
    }

    [Fact]
    public async Task Invalid_actor_token_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("actor_token", "not.a.token"), ("actor_token_type", AccessTokenType)]);

        Assert.True(response.IsError);
        Assert.Equal("invalid_grant", response.Error);
    }

    // -------------------------------------------------------------------------
    // may_act
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Actor_named_by_may_act_should_be_allowed()
    {
        var subjectToken = await GetUserTokenAsync(mayAct: """{"client_id":"client"}""");
        Assert.Equal("client", GetPayload(subjectToken)["may_act"]!["client_id"]!.GetValue<string>());
        var actorToken = await GetClientTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("actor_token", actorToken), ("actor_token_type", AccessTokenType)]);

        Assert.False(response.IsError, response.Raw);
        var payload = GetPayload(response.AccessToken!);
        Assert.Equal("client", payload["act"]!["client_id"]!.GetValue<string>());
        Assert.DoesNotContain("may_act", payload.Select(x => x.Key));
    }

    [Fact]
    public async Task Actor_not_named_by_may_act_should_fail()
    {
        var subjectToken = await GetUserTokenAsync(mayAct: """{"client_id":"client"}""");
        var actorToken = await GetClientTokenAsync("client.cnf");

        var response = await ExchangeAsync(subjectToken, extra: [("actor_token", actorToken), ("actor_token_type", AccessTokenType)]);

        Assert.True(response.IsError);
        Assert.Equal("invalid_grant", response.Error);
    }

    [Fact]
    public async Task Impersonation_by_a_client_not_named_by_may_act_should_fail()
    {
        var subjectToken = await GetUserTokenAsync(mayAct: """{"client_id":"client"}""");

        var response = await ExchangeAsync(subjectToken);

        Assert.True(response.IsError);
        Assert.Equal("invalid_grant", response.Error);
    }

    // -------------------------------------------------------------------------
    // audience and resource
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Audience_should_select_the_api_resource()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, scope: "api1 other_api", extra: [("audience", "other_api")]);

        Assert.False(response.IsError, response.Raw);
        var payload = GetPayload(response.AccessToken!);
        Assert.Equal(["other_api"], Strings(payload["aud"]));
        Assert.Equivalent(new[] { "api1", "other_api" }, Strings(payload["scope"]).ToArray(), strict: true);
    }

    [Fact]
    public async Task Audience_not_matching_the_scopes_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, scope: "api1", extra: [("audience", "other_api")]);

        Assert.True(response.IsError);
        Assert.Equal("invalid_target", response.Error);
    }

    [Fact]
    public async Task Resource_indicator_not_matching_an_api_resource_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, scope: "api1 other_api", extra: [("resource", "urn:other_api")]);

        // The test API resources are not URIs, so the indicator cannot match one.
        Assert.True(response.IsError);
        Assert.Equal("invalid_target", response.Error);
    }

    // -------------------------------------------------------------------------
    // Validation failures
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Client_without_the_grant_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, clientId: "client");

        Assert.True(response.IsError);
        Assert.Equal("unauthorized_client", response.Error);
    }

    [Fact]
    public async Task Missing_subject_token_should_fail()
    {
        var response = await _client.RequestTokenAsync(new TokenRequest
        {
            Address = TokenEndpoint,
            GrantType = TokenExchangeGrant,
            ClientId = "client.tokenexchange",
            ClientSecret = "secret",
            Parameters = { { "subject_token_type", AccessTokenType }, { "scope", "api2" } }
        }, TestContext.Current.CancellationToken);

        Assert.True(response.IsError);
        Assert.Equal("invalid_request", response.Error);
        Assert.Equal("subject_token is required", response.ErrorDescription);
    }

    [Fact]
    public async Task Missing_subject_token_type_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await _client.RequestTokenAsync(new TokenRequest
        {
            Address = TokenEndpoint,
            GrantType = TokenExchangeGrant,
            ClientId = "client.tokenexchange",
            ClientSecret = "secret",
            Parameters = { { "subject_token", subjectToken }, { "scope", "api2" } }
        }, TestContext.Current.CancellationToken);

        Assert.True(response.IsError);
        Assert.Equal("invalid_request", response.Error);
        Assert.Equal("subject_token_type is required", response.ErrorDescription);
    }

    [Fact]
    public async Task Unsupported_subject_token_type_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, subjectTokenType: "urn:ietf:params:oauth:token-type:refresh_token");

        Assert.True(response.IsError);
        Assert.Equal("invalid_request", response.Error);
    }

    [Fact]
    public async Task Invalid_subject_token_should_fail()
    {
        var response = await ExchangeAsync("not.a.token");

        Assert.True(response.IsError);
        Assert.Equal("invalid_grant", response.Error);
    }

    [Fact]
    public async Task Identity_token_sent_as_access_token_should_fail()
    {
        var idToken = await GetIdentityTokenAsync();

        var response = await ExchangeAsync(idToken, subjectTokenType: AccessTokenType);

        Assert.True(response.IsError);
        Assert.Equal("invalid_grant", response.Error);
    }

    [Fact]
    public async Task Unsupported_requested_token_type_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("requested_token_type", IdTokenType)]);

        Assert.True(response.IsError);
        Assert.Equal("invalid_request", response.Error);
    }

    [Fact]
    public async Task Requested_access_token_type_should_succeed()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, extra: [("requested_token_type", AccessTokenType)]);

        Assert.False(response.IsError, response.Raw);
        Assert.Equal(AccessTokenType, response.IssuedTokenType);
    }

    [Fact]
    public async Task Requesting_offline_access_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, scope: "api2 offline_access");

        Assert.True(response.IsError);
        Assert.Equal("invalid_scope", response.Error);
    }

    [Fact]
    public async Task Scope_not_allowed_for_the_client_should_fail()
    {
        var subjectToken = await GetUserTokenAsync();

        var response = await ExchangeAsync(subjectToken, scope: "api3");

        Assert.True(response.IsError);
        Assert.Equal("invalid_scope", response.Error);
    }

    // -------------------------------------------------------------------------
    // Discovery
    // -------------------------------------------------------------------------

    [Fact]
    public async Task Discovery_should_list_the_token_exchange_grant()
    {
        var json = JsonNode.Parse(await _client.GetStringAsync(DiscoveryEndpoint, TestContext.Current.CancellationToken))!;

        var grantTypes = json["grant_types_supported"]!.AsArray().Select(v => v!.GetValue<string>());
        Assert.Contains(TokenExchangeGrant, grantTypes);
    }
}
