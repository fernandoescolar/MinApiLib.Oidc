// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Clients;

public sealed class AddClientSecretTests(IdPFixture fixture)
{
    [Fact]
    public async Task Returns_200_with_a_generated_secret_that_authenticates_the_client()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("machine");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/clients", new { clientId, allowedGrantTypes = new[] { "client_credentials" }, allowedScopes = new[] { "orders.read" } })).StatusCode);
        var expiration = DateTime.UtcNow.AddDays(10);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { description = "Rotation", expiration });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.Equal("Rotation", body.GetProperty("secret").GetProperty("description").GetString());
        Assert.Equal(2, (await admin.GetJson($"/api/admin/clients/{clientId}")).GetProperty("secrets").GetArrayLength());
        using var machine = fixture.Factory.CreateClient();
        var token = await machine.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_secret"] = body.GetProperty("value").GetString()!,
            ["scope"] = "orders.read"
        });
        Assert.Equal(HttpStatusCode.OK, token.StatusCode);
    }

    [Fact]
    public async Task Keeps_the_value_the_caller_chose()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { value = "chosen-secret" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("chosen-secret", (await response.Json()).GetProperty("value").GetString());
    }

    [Fact]
    public async Task A_symmetric_key_authenticates_with_client_secret_jwt_and_is_stored_encrypted()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("machine");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/clients", new { clientId, allowedGrantTypes = new[] { "client_credentials" }, allowedScopes = new[] { "orders.read" } })).StatusCode);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { type = "SymmetricKey" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        Assert.Equal("SymmetricKey", body.GetProperty("secret").GetProperty("type").GetString());
        var key = body.GetProperty("value").GetString()!;
        var client = await fixture.Factory.Services.CreateScope().ServiceProvider.GetRequiredService<IClientStore>().FindClientByIdAsync(clientId);
        Assert.DoesNotContain(client!.ClientSecrets, s => s.Value.Contains(key, StringComparison.Ordinal));

        using var machine = fixture.Factory.CreateClient();
        var discovery = await machine.GetJson("/.well-known/openid-configuration");
        Assert.Contains("client_secret_jwt", discovery.GetProperty("token_endpoint_auth_methods_supported").EnumerateArray().Select(m => m.GetString()));
        var token = await machine.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["scope"] = "orders.read",
            ["client_assertion_type"] = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
            ["client_assertion"] = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = clientId,
                Audience = discovery.GetProperty("token_endpoint").GetString(),
                Expires = DateTime.UtcNow.AddMinutes(1),
                Claims = new Dictionary<string, object> { ["sub"] = clientId, ["jti"] = Guid.NewGuid().ToString() },
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha512)
            })
        });
        Assert.True(token.IsSuccessStatusCode, await token.Text());
    }

    [Theory]
    [InlineData("JWK", "ES256")]
    [InlineData("JWK", "RS256")]
    [InlineData("JWK", "ML-DSA-44")]
    [InlineData("JWK", "ML-DSA-65")]
    [InlineData("JWK", "ML-DSA-87")]
    [InlineData("X509CertificateBase64", "ES256")]
    [InlineData("X509CertificateBase64", "RS256")]
    [InlineData("X509CertificateBase64", "ML-DSA-65")]
    public async Task A_public_key_authenticates_with_private_key_jwt_until_it_is_removed(string type, string algorithm)
    {
        var postQuantum = algorithm.StartsWith("ML-DSA-", StringComparison.Ordinal);
        Assert.SkipUnless(!postQuantum || MLDsa.IsSupported, "The cryptographic library has no ML-DSA.");
        using var admin = await Browser.AdminAsync(fixture);
        var clientId = TestData.NewName("machine");
        Assert.Equal(HttpStatusCode.Created, (await admin.PostJson("/api/admin/clients", new { clientId, allowedGrantTypes = new[] { "client_credentials" }, allowedScopes = new[] { "orders.read" } })).StatusCode);
        using var rsaKey = RSA.Create(2048);
        using var ecKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var mldsaKey = postQuantum ? CryptoHelper.CreateMLDsaSecurityKey(algorithm).MLDsa : null;
        var request = algorithm switch
        {
            "RS256" => new CertificateRequest("CN=client", rsaKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1),
            "ES256" => new CertificateRequest("CN=client", ecKey, HashAlgorithmName.SHA256),
#pragma warning disable SYSLIB5006 // Experimental.
            _ => new CertificateRequest("CN=client", mldsaKey!)
#pragma warning restore SYSLIB5006
        };
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var value = type == "JWK" ? (mldsaKey != null ? PublicJwk(mldsaKey) : PublicJwk(algorithm == "RS256" ? rsaKey : ecKey)) : certificate.ExportCertificatePem();

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { type, value });

        Assert.True(response.IsSuccessStatusCode, await response.Text());
        var body = await response.Json();
        Assert.Equal(JsonValueKind.Null, body.GetProperty("value").ValueKind);
        Assert.Equal(type, body.GetProperty("secret").GetProperty("type").GetString());
        SecurityKey key = mldsaKey != null ? new MlDsaSecurityKey(mldsaKey) : algorithm == "RS256" ? new RsaSecurityKey(rsaKey) : new ECDsaSecurityKey(ecKey);
        Assert.Equal(HttpStatusCode.OK, await AuthenticateAsync());

        // The same key is not stored twice: removing it once has to be enough.
        var again = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { type, value });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Contains("The client already has this key.", await again.Text(), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.Delete($"/api/admin/clients/{clientId}/secrets/{body.GetProperty("secret").GetProperty("id").GetString()}")).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, await AuthenticateAsync());

        async Task<HttpStatusCode> AuthenticateAsync()
        {
            using var machine = fixture.Factory.CreateClient();
            var discovery = await machine.GetJson("/.well-known/openid-configuration");
            return (await machine.PostForm("/connect/token", new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["scope"] = "orders.read",
                ["client_assertion_type"] = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
                ["client_assertion"] = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
                {
                    Issuer = clientId,
                    Audience = discovery.GetProperty("token_endpoint").GetString(),
                    Expires = DateTime.UtcNow.AddMinutes(1),
                    Claims = new Dictionary<string, object> { ["sub"] = clientId, ["jti"] = Guid.NewGuid().ToString() },
                    SigningCredentials = new SigningCredentials(key, algorithm)
                })
            })).StatusCode;
        }
    }

    [Theory]
    [InlineData("JWK", null, "Give the public key of the client.")]
    [InlineData("JWK", "not json", "The value is not a JSON Web Key with a public RSA, EC or ML-DSA key.")]
    [InlineData("JWK", "[]", "The value is not a JSON Web Key with a public RSA, EC or ML-DSA key.")]
    [InlineData("JWK", "{\"kty\":\"RSA\",\"e\":\"AQAB\"}", "The value is not a JSON Web Key with a public RSA, EC or ML-DSA key.")]
    [InlineData("JWK", "{\"kty\":\"EC\",\"crv\":\"P-256\",\"x\":\"AQAB\",\"y\":\"AQAB\"}", "The value is not a JSON Web Key with a public RSA, EC or ML-DSA key.")]
    [InlineData("JWK", "{\"kty\":\"AKP\",\"alg\":\"ML-DSA-65\",\"pub\":\"AQAB\"}", "The value is not a JSON Web Key with a public RSA, EC or ML-DSA key.")]
    [InlineData("JWK", "{\"kty\":\"AKP\",\"pub\":\"AQAB\"}", "The value is not a JSON Web Key with a public RSA, EC or ML-DSA key.")]
    [InlineData("JWK", "{\"kty\":\"AKP\",\"alg\":\"ML-DSA-65\",\"priv\":\"AQAB\"}", "The key has its private part.")]
    [InlineData("JWK", "{\"keys\":[]}", "Give one key, not a key set.")]
    [InlineData("JWK", "{\"kty\":\"oct\",\"k\":\"AQAB\"}", "The key has its private part.")]
    [InlineData("JWK", "{\"kty\":\"RSA\",\"use\":\"enc\"}", "The key is not for signing.")]
    [InlineData("X509CertificateBase64", null, "Give the public key of the client.")]
    [InlineData("X509CertificateBase64", "AQAB", "The value is not an X.509 certificate in PEM or Base64.")]
    [InlineData("X509CertificateBase64", "-----BEGIN PRIVATE KEY-----", "The value has a private key.")]
    public async Task Returns_400_when_the_public_key_is_not_valid(string type, string? value, string message)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { type, value });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_400_when_the_rsa_key_is_short()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin);
        using var key = RSA.Create(1024);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { type = "JWK", value = PublicJwk(key) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("An RSA key has at least 2048 bits.", await response.Text(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("SymmetricKey", "too-short", "A symmetric key has at least 32 bytes.")]
    [InlineData("Other", null, "The type is SharedSecret, SymmetricKey, JWK or X509CertificateBase64.")]
    public async Task Returns_400_when_the_secret_is_not_valid(string type, string? value, string message)
    {
        using var admin = await Browser.AdminAsync(fixture);
        var (clientId, _) = await ClientTestData.CreateClientAsync(admin);

        var response = await admin.PostJson($"/api/admin/clients/{clientId}/secrets", new { type, value });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_404_when_the_client_does_not_exist()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PostJson("/api/admin/clients/missing/secrets", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static string PublicJwk(MLDsa key)
        => JsonSerializer.Serialize(new { kty = "AKP", alg = key.Algorithm.Name, pub = Base64UrlEncoder.Encode(key.ExportMLDsaPublicKey()) });

    private static string PublicJwk(AsymmetricAlgorithm key)
    {
        if (key is RSA rsa)
        {
            var parameters = rsa.ExportParameters(false);
            return JsonSerializer.Serialize(new { kty = "RSA", n = Base64UrlEncoder.Encode(parameters.Modulus), e = Base64UrlEncoder.Encode(parameters.Exponent) });
        }

        var point = ((ECDsa)key).ExportParameters(false).Q;
        return JsonSerializer.Serialize(new { kty = "EC", crv = "P-256", x = Base64UrlEncoder.Encode(point.X), y = Base64UrlEncoder.Encode(point.Y) });
    }
}
