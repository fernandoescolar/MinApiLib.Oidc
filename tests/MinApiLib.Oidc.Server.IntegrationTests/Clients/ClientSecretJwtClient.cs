// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

#nullable enable

namespace MinApiLib.Oidc.Server.IntegrationTests.Clients;

/// <summary>
/// Client authentication with <c>client_secret_jwt</c> (OpenID Connect Core section 9, RFC 7523).
/// </summary>
public sealed class ClientSecretJwtClient : IDisposable
{
    internal const string Key = "0123456789abcdef0123456789abcdef0123456789abcdef";
    internal const string ExpiredKey = "expired-expired-expired-expired-expired-expired!";

    private const string TokenEndpoint = "https://idsvr4/connect/token";
    private const string ClientId = "client.secretjwt";

    private readonly IHost _host;
    private readonly HttpClient _client;

    public ClientSecretJwtClient()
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
    [InlineData("HS256")]
    [InlineData("HS384")]
    public async Task An_assertion_signed_with_the_key_authenticates(string algorithm)
    {
        var response = await RequestAsync(Assertion(algorithm: algorithm));

        Assert.False(response.IsError, response.Raw);
    }

    [Fact]
    public async Task The_issuer_identifier_is_an_audience_too()
    {
        var response = await RequestAsync(Assertion(audience: "https://idsvr4"));

        Assert.False(response.IsError, response.Raw);
    }

    [Fact]
    public async Task An_assertion_is_accepted_once()
    {
        var assertion = Assertion();

        Assert.False((await RequestAsync(assertion)).IsError);
        AssertInvalidClient(await RequestAsync(assertion));
    }

    [Fact]
    public async Task Another_key_is_refused()
        => AssertInvalidClient(await RequestAsync(Assertion(key: "another-another-another-another-another-another!")));

    [Fact]
    public async Task An_expired_secret_is_refused()
        => AssertInvalidClient(await RequestAsync(Assertion(key: ExpiredKey)));

    [Fact]
    public async Task Another_audience_is_refused()
        => AssertInvalidClient(await RequestAsync(Assertion(audience: "https://other.example")));

    [Fact]
    public async Task An_expired_assertion_is_refused()
        => AssertInvalidClient(await RequestAsync(Assertion(expires: DateTime.UtcNow.AddMinutes(-10))));

    [Fact]
    public async Task An_assertion_without_jti_is_refused()
        => AssertInvalidClient(await RequestAsync(Assertion(jti: null)));

    // RFC 7518 section 3.2: the key is 48 characters, and HS512 needs 64. The token is signed by hand because the
    // library refuses to sign with a short key as well.
    [Fact]
    public async Task A_key_too_short_for_the_algorithm_is_refused()
        => AssertInvalidClient(await RequestAsync(SignedByHand("HS512", HMACSHA512.HashData)));

    [Fact]
    public async Task The_hash_of_a_shared_secret_is_not_a_key()
    {
        AssertInvalidClient(await RequestAsync(Assertion(clientId: "client.hashedsecret")));
        AssertInvalidClient(await RequestAsync(Assertion(clientId: "client.hashedsecret", key: Key.Sha256())));
    }

    [Fact]
    public async Task The_key_is_not_a_password()
    {
        var response = await _client.RequestClientCredentialsTokenAsync(new ClientCredentialsTokenRequest
        {
            Address = TokenEndpoint,
            ClientId = ClientId,
            ClientSecret = Key,
            Scope = "api1"
        }, TestContext.Current.CancellationToken);

        InvalidClientAssert.Unauthorized(response);
    }

    // Algorithm confusion: the public certificate of a private_key_jwt client used as an HMAC key.
    [Fact]
    public async Task A_public_key_is_not_an_hmac_key()
    {
        var certificate = Convert.ToBase64String(TestCert.Load().RawData);

        AssertInvalidClient(await RequestAsync(Assertion(clientId: "certificate_base64_valid", key: certificate)));
    }

    [Fact]
    public async Task Discovery_announces_the_method_and_its_algorithms()
    {
        var json = JsonNode.Parse(await _client.GetStringAsync("https://idsvr4/.well-known/openid-configuration", TestContext.Current.CancellationToken))!;

        Assert.Contains("client_secret_jwt", json["token_endpoint_auth_methods_supported"]!.AsArray().Select(n => n!.GetValue<string>()));
        var algorithms = json["token_endpoint_auth_signing_alg_values_supported"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        Assert.Contains("HS256", algorithms);
        Assert.Contains("RS256", algorithms);
    }

    private static void AssertInvalidClient(TokenResponse response)
    {
        Assert.True(response.IsError);
        Assert.Equal("invalid_client", response.Error);
    }

    private Task<TokenResponse> RequestAsync(string assertion)
        => _client.RequestClientCredentialsTokenAsync(new ClientCredentialsTokenRequest
        {
            Address = TokenEndpoint,
            ClientAssertion = { Type = OidcConstants.ClientAssertionTypes.JwtBearer, Value = assertion },
            Scope = "api1"
        }, TestContext.Current.CancellationToken);

    private static string Assertion(string clientId = ClientId, string key = Key, string audience = TokenEndpoint, string algorithm = "HS256", DateTime? expires = null, string? jti = "")
    {
        var claims = new List<Claim> { new("sub", clientId) };
        if (jti != null)
        {
            claims.Add(new Claim("jti", jti.Length > 0 ? jti : Guid.NewGuid().ToString()));
        }

        var end = expires ?? DateTime.UtcNow.AddMinutes(1);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(clientId, audience, claims, end.AddMinutes(-2), end,
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), algorithm)));
    }

    private static string SignedByHand(string algorithm, Func<byte[], byte[], byte[]> hmac)
    {
        var header = Base64Url.EncodeToString(Encoding.UTF8.GetBytes($$"""{"alg":"{{algorithm}}","typ":"JWT"}"""));
        var exp = DateTimeOffset.UtcNow.AddMinutes(1).ToUnixTimeSeconds();
        var payload = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
            $$"""{"iss":"{{ClientId}}","sub":"{{ClientId}}","aud":"{{TokenEndpoint}}","jti":"{{Guid.NewGuid()}}","exp":{{exp}}}"""));
        return $"{header}.{payload}.{Base64Url.EncodeToString(hmac(Encoding.UTF8.GetBytes(Key), Encoding.ASCII.GetBytes($"{header}.{payload}")))}";
    }
}
