// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.TrustedIssuers;

public sealed class CreateOrUpdateTrustedIssuerTests(IdPFixture fixture)
{
    [Theory]
    [InlineData("userName", "ES256")]
    [InlineData("subjectId", "ES256")]
    [InlineData("subjectId", "ML-DSA-65")]
    public async Task Returns_201_and_a_client_gets_tokens_for_the_user_an_assertion_names(string subjectType, string algorithm)
    {
        Assert.SkipUnless(algorithm == "ES256" || MLDsa.IsSupported, "The cryptographic library has no ML-DSA.");
        var mldsa = algorithm == "ES256" ? null : CryptoHelper.CreateMLDsaSecurityKey(algorithm);
        using var admin = await Browser.AdminAsync(fixture);
        var issuer = TrustedIssuerTestData.NewIssuer();
        var userName = TestData.NewName("user");
        var created = await admin.PostJson("/api/admin/users", new { userName, password = "Plain-123456" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var userId = (await created.Json()).GetProperty("id").GetString()!;
        var clientId = TestData.NewName("partner");
        var client = await admin.PostJson("/api/admin/clients", new { clientId, allowedGrantTypes = new[] { GrantType.JwtBearer }, allowedScopes = new[] { "orders.read" } });
        Assert.Equal(HttpStatusCode.Created, client.StatusCode);
        var secret = (await client.Json()).GetProperty("clientSecret").GetString()!;

        var response = await admin.PutJson("/api/admin/trusted-issuers", new { issuer, jsonWebKeySet = mldsa == null ? TrustedIssuerTestData.KeySet() : TrustedIssuerTestData.KeySet(mldsa), subjectType, allowedSigningAlgorithms = new[] { algorithm } });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var partner = fixture.Factory.CreateClient();
        var token = await partner.PostForm("/connect/token", new Dictionary<string, string>
        {
            ["grant_type"] = GrantType.JwtBearer,
            ["client_id"] = clientId,
            ["client_secret"] = secret,
            ["scope"] = "orders.read",
            ["assertion"] = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = issuer,
                Audience = (await partner.GetJson("/.well-known/openid-configuration")).GetProperty("issuer").GetString(),
                Expires = DateTime.UtcNow.AddMinutes(1),
                Claims = new Dictionary<string, object> { ["sub"] = subjectType == "userName" ? userName : userId, ["jti"] = Guid.NewGuid().ToString() },
                SigningCredentials = new SigningCredentials(mldsa == null ? TrustedIssuerTestData.Key : mldsa, algorithm)
            })
        });
        Assert.True(token.IsSuccessStatusCode, await token.Text());
        var accessToken = new JsonWebToken((await token.Json()).GetProperty("access_token").GetString());
        Assert.Equal(userId, accessToken.Subject);
    }

    [Fact]
    public async Task Returns_200_when_it_replaces_an_existing_issuer()
    {
        using var admin = await Browser.AdminAsync(fixture);
        var issuer = TrustedIssuerTestData.NewIssuer();
        Assert.Equal(HttpStatusCode.Created, (await admin.PutJson("/api/admin/trusted-issuers", new { issuer, jwksUri = "https://keys.example/jwks" })).StatusCode);

        var response = await admin.PutJson("/api/admin/trusted-issuers", new { issuer, jwksUri = "https://keys.example/jwks", displayName = "Second" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Second", (await response.Json()).GetProperty("displayName").GetString());
    }

    [Theory]
    [InlineData("null", "Invalid trusted issuer.")]
    [InlineData("{}", "The issuer is required")]
    [InlineData("""{"issuer":"https://a.example"}""", "Give its key set")]
    [InlineData("""{"issuer":"https://a.example","jwksUri":"http://a.example/jwks"}""", "Give its key set")]
    [InlineData("""{"issuer":"https://a.example","jsonWebKeySet":"nothing"}""", "The key set is not")]
    [InlineData("""{"issuer":"https://a.example","jwksUri":"https://a.example/jwks","allowedSigningAlgorithms":["HS256"]}""", "The algorithm HS256 is not supported.")]
    [InlineData("""{"issuer":"https://a.example","jwksUri":"https://a.example/jwks","subjectType":"externalLogin"}""", "Pick the identity provider")]
    public async Task Returns_400_when_the_issuer_is_not_valid(string json, string message)
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutRawJson("/api/admin/trusted-issuers", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Returns_400_for_a_key_set_with_the_private_key()
    {
        using var admin = await Browser.AdminAsync(fixture);

        var response = await admin.PutJson("/api/admin/trusted-issuers", new { issuer = TrustedIssuerTestData.NewIssuer(), jsonWebKeySet = TrustedIssuerTestData.KeySet(withPrivateKey: true) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
