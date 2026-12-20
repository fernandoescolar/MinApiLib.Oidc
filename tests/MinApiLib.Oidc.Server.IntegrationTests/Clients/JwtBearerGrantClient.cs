// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

#nullable enable

namespace MinApiLib.Oidc.Server.IntegrationTests.Clients;

/// <summary>
/// The JWT bearer authorization grant (RFC 7523 section 2.1) at the token endpoint.
/// </summary>
public sealed class JwtBearerGrantClient : IDisposable
{
    private const string TokenEndpoint = "https://idsvr4/connect/token";
    private const string Subject = "88421113";

    private readonly IHost _host;
    private readonly HttpClient _client;

    public JwtBearerGrantClient()
    {
        _host = new HostBuilder().ConfigureWebHost(webHost => webHost.UseTestServer().UseStartup<Startup>()).Start();
        _client = _host.GetTestServer().CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _host.Dispose();
    }

    [Theory]
    [InlineData(TokenEndpoint)]
    [InlineData("https://idsvr4")]
    public async Task An_assertion_of_a_trusted_issuer_gets_an_access_token_for_the_user(string audience)
    {
        var response = await RequestAsync(Assertion(audience: audience));

        Assert.False(response.IsError, response.Raw);
        Assert.Null(response.RefreshToken);
        var payload = JsonNode.Parse(Base64Url.DecodeFromChars(response.AccessToken!.Split('.')[1]))!;
        Assert.Equal(Subject, payload["sub"]!.GetValue<string>());
        Assert.Equal("client.jwtbearer", payload["client_id"]!.GetValue<string>());
        Assert.Equal("api1", payload["scope"]!.AsArray().Single()!.GetValue<string>());
        Assert.Equal(TrustedIssuers.Partner, payload["idp"]!.GetValue<string>());
    }

    [Fact]
    public async Task An_assertion_is_accepted_once()
    {
        var assertion = Assertion();

        Assert.False((await RequestAsync(assertion)).IsError);
        AssertError("invalid_grant", await RequestAsync(assertion));
    }

    [Fact]
    public async Task A_refused_scope_does_not_spend_the_assertion()
    {
        var assertion = Assertion();

        AssertError("invalid_scope", await RequestAsync(assertion, scope: "unknown"));
        Assert.False((await RequestAsync(assertion)).IsError);
    }

    [Fact]
    public async Task An_unknown_issuer_is_refused()
        => AssertError("invalid_grant", await RequestAsync(Assertion(issuer: "https://unknown.example")));

    [Fact]
    public async Task A_disabled_issuer_is_refused()
        => AssertError("invalid_grant", await RequestAsync(Assertion(issuer: TrustedIssuers.Disabled)));

    [Fact]
    public async Task Another_audience_is_refused()
        => AssertError("invalid_grant", await RequestAsync(Assertion(audience: "https://other.example")));

    [Fact]
    public async Task An_unknown_user_is_refused()
        => AssertError("invalid_grant", await RequestAsync(Assertion(subject: "nobody")));

    [Fact]
    public async Task An_expired_assertion_is_refused()
        => AssertError("invalid_grant", await RequestAsync(Assertion(lifetime: TimeSpan.FromMinutes(-5))));

    [Fact]
    public async Task An_assertion_that_lives_too_long_is_refused()
        => AssertError("invalid_grant", await RequestAsync(Assertion(lifetime: TimeSpan.FromDays(1))));

    [Fact]
    public async Task An_assertion_without_jti_is_refused()
        => AssertError("invalid_grant", await RequestAsync(Assertion(withJti: false)));

    [Fact]
    public async Task Another_key_is_refused()
    {
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        AssertError("invalid_grant", await RequestAsync(Assertion(key: new ECDsaSecurityKey(other) { KeyId = TrustedIssuers.Key.KeyId })));
    }

    [Fact]
    public async Task An_unsigned_assertion_is_refused()
    {
        var parts = Assertion().Split('.');
        var header = Base64Url.EncodeToString("""{"alg":"none","typ":"JWT"}"""u8);

        AssertError("invalid_grant", await RequestAsync($"{header}.{parts[1]}."));
    }

    [Theory]
    [InlineData("not a jwt")]
    [InlineData("a.b.c")]
    public async Task Garbage_is_refused(string assertion)
        => AssertError("invalid_grant", await RequestAsync(assertion));

    [Fact]
    public async Task A_missing_assertion_is_an_invalid_request()
        => AssertError("invalid_request", await RequestAsync(null));

    [Fact]
    public async Task The_issuer_limits_the_clients()
    {
        Assert.False((await RequestAsync(Assertion(issuer: TrustedIssuers.Limited))).IsError);
        AssertError("invalid_grant", await RequestAsync(Assertion(issuer: TrustedIssuers.Limited), clientId: "client.jwtbearer.other"));
    }

    [Fact]
    public async Task The_issuer_limits_the_scopes()
        => AssertError("invalid_scope", await RequestAsync(Assertion(issuer: TrustedIssuers.Limited), scope: "api1 api2"));

    [Fact]
    public async Task A_refresh_token_cannot_be_requested()
        => AssertError("invalid_scope", await RequestAsync(Assertion(), scope: "api1 offline_access"));

    [Fact]
    public async Task The_client_needs_the_grant_type()
        => AssertError("unauthorized_client", await RequestAsync(Assertion(), clientId: "client"));

    [Fact]
    public async Task The_client_authenticates()
        => InvalidClientAssert.Unauthorized(await RequestAsync(Assertion(), clientSecret: "wrong"));

    [Fact]
    public async Task Discovery_lists_the_grant()
    {
        var json = JsonNode.Parse(await _client.GetStringAsync("https://idsvr4/.well-known/openid-configuration", TestContext.Current.CancellationToken))!;

        Assert.Contains(GrantType.JwtBearer, json["grant_types_supported"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    private static void AssertError(string error, TokenResponse response)
    {
        Assert.True(response.IsError);
        Assert.Equal(error, response.Error);
    }

    private Task<TokenResponse> RequestAsync(string? assertion, string scope = "api1", string clientId = "client.jwtbearer", string clientSecret = "secret")
    {
        var request = new TokenRequest
        {
            Address = TokenEndpoint,
            GrantType = GrantType.JwtBearer,
            ClientId = clientId,
            ClientSecret = clientSecret,
            Parameters = { { "scope", scope } }
        };
        if (assertion != null)
        {
            request.Parameters.Add("assertion", assertion);
        }

        return _client.RequestTokenAsync(request, TestContext.Current.CancellationToken);
    }

    private static string Assertion(string issuer = TrustedIssuers.Partner, string audience = TokenEndpoint, string subject = Subject,
        TimeSpan? lifetime = null, bool withJti = true, SecurityKey? key = null)
    {
        var claims = new List<Claim> { new("sub", subject) };
        if (withJti)
        {
            claims.Add(new Claim("jti", Guid.NewGuid().ToString()));
        }

        var expires = DateTime.UtcNow + (lifetime ?? TimeSpan.FromMinutes(5));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(issuer, audience, claims, expires.AddDays(-2), expires,
            new SigningCredentials(key ?? TrustedIssuers.Key, SecurityAlgorithms.EcdsaSha256)));
    }
}
