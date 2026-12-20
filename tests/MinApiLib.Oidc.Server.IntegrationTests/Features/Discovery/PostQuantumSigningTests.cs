// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Features.Discovery;

/// <summary>Signatures with ML-DSA (FIPS 204, RFC 9964): the keys of the server and the ones of its clients.</summary>
public class PostQuantumSigningTests : IDisposable
{
    private const string Category = "Post-quantum signatures";
    private const string RedirectUri = "https://client/callback";

    private readonly OidcServerPipeline _pipeline = new();
    private readonly InMemorySigningKeyStore _store = new();

    public void Dispose()
    {
        _pipeline.Dispose();
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData("ML-DSA-44")]
    [InlineData("ML-DSA-65")]
    [InlineData("ML-DSA-87")]
    [Trait("Category", Category)]
    public async Task An_automatic_key_signs_for_the_API_that_asks_for_it_and_works_after_a_restart(string algorithm)
    {
        Assert.SkipUnless(MLDsa.IsSupported, "The cryptographic library has no ML-DSA.");
        Start(algorithm);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(await TokenAsync("pq"));
        var other = new JwtSecurityTokenHandler().ReadJwtToken(await TokenAsync("classic"));

        Assert.Equal(algorithm, token.Header.Alg);
        Assert.Equal("RS256", other.Header.Alg);
        var key = (await KeysAsync()).Single(k => k["kid"].ToString() == token.Header.Kid);
        Assert.Equal(("AKP", algorithm, "sig"), (key["kty"].ToString(), key["alg"].ToString(), key["use"].ToString()));
        Assert.Null(key["priv"]);
        Assert.Null(key["x5c"]);

        // Another server with the same keys reads the private one from the store.
        using var restarted = new PostQuantumSigningTests(_store);
        restarted.Start(algorithm);
        var again = await restarted.TokenAsync("pq");
        Assert.Equal(token.Header.Kid, new JwtSecurityTokenHandler().ReadJwtToken(again).Header.Kid);
        await AssertSignedAsync(again, key);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task A_certificate_signs_and_is_published_with_its_key()
    {
        Assert.SkipUnless(MLDsa.IsSupported, "The cryptographic library has no ML-DSA.");
        using var mldsa = MLDsa.GenerateKey(MLDsaAlgorithm.MLDsa65);
        using var certificate = Certificate(mldsa);
        _pipeline.OnPostConfigureServices += services => services.AddOidcServerBuilder().AddSigningCredential(certificate, "ML-DSA-65");
        Configure("ML-DSA-65");

        var token = await TokenAsync("pq");

        var key = Assert.Single(await KeysAsync(), k => k["kty"].ToString() == "AKP");
        Assert.Equal(Base64UrlEncoder.Encode(mldsa.ExportMLDsaPublicKey()), key["pub"].ToString());
        Assert.Equal(Convert.ToBase64String(certificate.RawData), key["x5c"][0].ToString());
        await AssertSignedAsync(token, key);
    }

    [Fact]
    [Trait("Category", Category)]
    public void A_key_is_only_for_its_algorithm()
    {
        Assert.SkipUnless(MLDsa.IsSupported, "The cryptographic library has no ML-DSA.");
        using var mldsa = MLDsa.GenerateKey(MLDsaAlgorithm.MLDsa65);
        using var certificate = Certificate(mldsa);
        var builder = new ServiceCollection().AddOidcServerBuilder();

        Assert.Throws<InvalidOperationException>(() => builder.AddSigningCredential(new MlDsaSecurityKey(mldsa), "ML-DSA-87"));
        Assert.Throws<InvalidOperationException>(() => builder.AddSigningCredential(new MlDsaSecurityKey(mldsa), "RS256"));
        Assert.Throws<InvalidOperationException>(() => builder.AddSigningCredential(CryptoHelper.CreateRsaSecurityKey(), "ML-DSA-65"));
        // RS256 is the algorithm of the overload when nobody says one.
        Assert.Throws<InvalidOperationException>(() => builder.AddSigningCredential(certificate));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", Category)]
    public async Task A_client_signs_its_request_objects(bool ownKey)
    {
        Assert.SkipUnless(MLDsa.IsSupported, "The cryptographic library has no ML-DSA.");
        var key = CryptoHelper.CreateMLDsaSecurityKey();
        _pipeline.IdentityScopes.Add(new IdentityResources.OpenId());
        _pipeline.Clients.Add(new Client
        {
            ClientId = "signer",
            AllowedGrantTypes = GrantTypes.Code,
            RequireClientSecret = false,
            RequirePkce = false,
            RequireRequestObject = true,
            RedirectUris = { RedirectUri },
            AllowedScopes = { "openid" },
            ClientSecrets = { new Secret { Type = OidcServerConstants.SecretTypes.JsonWebKey, Value = JsonSerializer.Serialize(new { kty = "AKP", alg = "ML-DSA-65", kid = key.KeyId, pub = Base64UrlEncoder.Encode(key.MLDsa.ExportMLDsaPublicKey()) }) } }
        });
        _pipeline.Initialize();
        var signer = ownKey ? key : new MlDsaSecurityKey(MLDsa.GenerateKey(MLDsaAlgorithm.MLDsa65)) { KeyId = key.KeyId };
        var request = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("signer", OidcServerPipeline.BaseUrl,
            [new Claim("client_id", "signer"), new Claim("response_type", "code"), new Claim("scope", "openid"), new Claim("redirect_uri", RedirectUri)],
            DateTime.UtcNow, DateTime.UtcNow.AddMinutes(5), new SigningCredentials(signer, "ML-DSA-65")));

        await _pipeline.BrowserClient.GetAsync(_pipeline.CreateAuthorizeUrl(clientId: "signer", responseType: "code", extra: Parameters.FromObject(new { request })), TestContext.Current.CancellationToken);

        Assert.Equal(ownKey, _pipeline.LoginRequest != null);
        Assert.Equal(ownKey ? null : "invalid_request_object", _pipeline.ErrorMessage?.Error);
    }

    [Fact]
    [Trait("Category", Category)]
    public async Task Discovery_announces_ML_DSA_only_where_the_platform_has_it()
    {
        _pipeline.Initialize();

        var document = JsonNode.Parse(await _pipeline.BackChannelClient.GetStringAsync(OidcServerPipeline.DiscoveryEndpoint, TestContext.Current.CancellationToken));

        foreach (var name in new[] { "request_object_signing_alg_values_supported", "dpop_signing_alg_values_supported" })
        {
            Assert.Equal(MLDsa.IsSupported, document[name].AsArray().Select(a => a.ToString()).Contains("ML-DSA-65"));
        }
    }

    /// <summary>The example of the OpenID Connect Token Hash Algorithm Implementer's Guide 1.0.</summary>
    [Fact]
    [Trait("Category", Category)]
    public void The_hash_of_a_token_is_the_one_of_the_guide()
    {
        Assert.SkipUnless(Shake256.IsSupported, "The cryptographic library has no SHAKE256.");

        Assert.Equal("sB_U72jyb0WgtX8TsVoqJnm6CD295W9gfSDRxkilB3I",
            CryptoHelper.CreateHashClaimValue("YmJiZTAwYmYtMzgyOC00NzhkLTkyOTItNjJjNDM3MGYzOWIy9sFhvH8K_x8UIHj1osisS57f5DduL", "ML-DSA-65"));
    }

    public PostQuantumSigningTests()
    {
    }

    private PostQuantumSigningTests(InMemorySigningKeyStore store) => _store = store;

    private void Start(string algorithm)
    {
        _pipeline.OnPostConfigureServices += services => services.AddSingleton<ISigningKeyStore>(_store);
        Configure(algorithm);
        _pipeline.Options.KeyManagement.Enabled = true;
        _pipeline.Options.KeyManagement.DataProtectKeys = false;
        _pipeline.Options.KeyManagement.SigningAlgorithms = ["RS256", algorithm];
    }

    private void Configure(string algorithm)
    {
        _pipeline.Clients.Add(new Client
        {
            ClientId = "client",
            ClientSecrets = { new Secret("secret".Sha256()) },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AllowedScopes = { "pq", "classic" }
        });
        _pipeline.ApiScopes.AddRange([new ApiScope("pq"), new ApiScope("classic")]);
        _pipeline.ApiResources.AddRange([new ApiResource("pq.api") { Scopes = { "pq" }, AllowedAccessTokenSigningAlgorithms = { algorithm } }, new ApiResource("classic.api") { Scopes = { "classic" } }]);
        _pipeline.Initialize();
    }

    private async Task<string> TokenAsync(string scope)
    {
        var token = await _pipeline.BackChannelClient.RequestClientCredentialsTokenAsync(new ClientCredentialsTokenRequest
        {
            Address = OidcServerPipeline.TokenEndpoint,
            ClientId = "client",
            ClientSecret = "secret",
            Scope = scope
        }, TestContext.Current.CancellationToken);
        Assert.False(token.IsError, token.Error);
        return token.AccessToken;
    }

    private async Task<List<JsonNode>> KeysAsync()
        => [.. JsonNode.Parse(await _pipeline.BackChannelClient.GetStringAsync(OidcServerPipeline.DiscoveryKeysEndpoint, TestContext.Current.CancellationToken))["keys"].AsArray()];

    private static async Task AssertSignedAsync(string token, JsonNode key)
    {
        var result = await new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = OidcServerPipeline.BaseUrl,
            ValidAudience = "pq.api",
            IssuerSigningKey = new Microsoft.IdentityModel.Tokens.JsonWebKey(key.ToJsonString())
        });
        Assert.True(result.IsValid, result.Exception?.Message);
    }

    private static X509Certificate2 Certificate(MLDsa key)
    {
#pragma warning disable SYSLIB5006 // Experimental.
        return new CertificateRequest("CN=signing", key).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
#pragma warning restore SYSLIB5006
    }
}
