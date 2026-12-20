// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.DPoP.Tests;

public class DPoPProofValidatorTests
{
    private static readonly Uri Url = new("https://api.example/orders");

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static (DPoPProofValidator Validator, Clock Clock) Create(DPoPProofValidationOptions? options = null)
    {
        var clock = new Clock();
        return (new DPoPProofValidator(options ?? new DPoPProofValidationOptions(), new InMemoryDPoPReplayCache(clock), clock), clock);
    }

    [Fact]
    public async Task Valid_proof_gives_the_key_thumbprint_and_the_nonce()
    {
        var (validator, clock) = Create();
        using var key = DPoPKey.CreateECDsa();
        var proof = DPoPProof.Create(key, HttpMethod.Get, new Uri(Url + "?page=2"), "token", "server-nonce", clock.Now);

        var result = await validator.ValidateAsync(proof, "GET", Url, "token", TestContext.Current.CancellationToken);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(key.Thumbprint, result.Thumbprint);
        Assert.Equal("server-nonce", result.Nonce);
    }

    [Theory]
    [InlineData("RSA")]
    [InlineData("ML-DSA-44")]
    [InlineData("ML-DSA-65")]
    [InlineData("ML-DSA-87")]
    public async Task Proofs_of_other_keys_are_accepted_too(string kind)
    {
        var (validator, clock) = Create();
        using var key = DPoPKeyTests.Create(kind);

        var result = await validator.ValidateAsync(DPoPProof.Create(key, HttpMethod.Post, Url, issuedAt: clock.Now), "POST", Url, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsValid, result.Error);
    }

    [Theory]
    [InlineData("method", "htm does not match")]
    [InlineData("url", "htu does not match")]
    [InlineData("token", "ath does not match")]
    [InlineData("old", "outside the accepted window")]
    [InlineData("future", "outside the accepted window")]
    [InlineData("malformed", "Malformed")]
    [InlineData("bad-segments", "Malformed")]
    [InlineData("path-case", "htu does not match")]
    public async Task Proof_for_another_request_or_time_is_rejected(string fault, string error)
    {
        var (validator, clock) = Create();
        using var key = DPoPKey.CreateECDsa();
        var issuedAt = fault switch { "old" => clock.Now.AddMinutes(-3), "future" => clock.Now.AddMinutes(3), _ => clock.Now };
        var proofUrl = fault switch { "url" => new Uri("https://api.example/invoices"), "path-case" => new Uri("https://api.example/Orders"), _ => Url };
        var proof = fault switch
        {
            "malformed" => "not-a-jwt",
            "bad-segments" => "eyJhbGciOiJFUzI1NiJ9.!!!.x",
            _ => DPoPProof.Create(key, HttpMethod.Get, proofUrl, "token", issuedAt: issuedAt)
        };

        var result = await validator.ValidateAsync(proof, fault == "method" ? "POST" : "GET", Url, fault == "token" ? "other-token" : "token", TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(error, result.Error);
    }

    [Fact]
    public async Task ML_DSA_proof_with_the_private_key_is_rejected()
    {
        var (validator, clock) = Create();
        using var key = DPoPKeyTests.Create("ML-DSA-65");
        var proof = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            TokenType = DPoPConstants.ProofTokenType,
            Claims = new Dictionary<string, object> { ["jti"] = "1", ["htm"] = "GET", ["htu"] = Url.ToString(), ["iat"] = clock.Now.ToUnixTimeSeconds() },
            AdditionalHeaderClaims = new Dictionary<string, object> { ["jwk"] = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(key.ToJwk())! },
            SigningCredentials = new SigningCredentials(key.SecurityKey, key.Algorithm)
        });

        var result = await validator.ValidateAsync(proof, "GET", Url, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Contains("must be a public", result.Error);
    }

    [Fact]
    public async Task Algorithm_that_is_not_accepted_is_rejected()
    {
        var (validator, clock) = Create(new DPoPProofValidationOptions { SupportedAlgorithms = [SecurityAlgorithms.RsaSsaPssSha256] });
        using var key = DPoPKey.CreateECDsa();

        var result = await validator.ValidateAsync(DPoPProof.Create(key, HttpMethod.Get, Url, issuedAt: clock.Now), "GET", Url, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Contains("unsupported algorithm", result.Error);
    }

    [Fact]
    public async Task Proof_is_accepted_once()
    {
        var (validator, clock) = Create();
        using var key = DPoPKey.CreateECDsa();
        var proof = DPoPProof.Create(key, HttpMethod.Get, Url, issuedAt: clock.Now);

        Assert.True((await validator.ValidateAsync(proof, "GET", Url, cancellationToken: TestContext.Current.CancellationToken)).IsValid);
        Assert.Contains("already been used", (await validator.ValidateAsync(proof, "GET", Url, cancellationToken: TestContext.Current.CancellationToken)).Error);
    }
}
