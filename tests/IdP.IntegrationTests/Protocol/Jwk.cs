// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Protocol;

/// <summary>Keys of the clients, as JSON Web Keys.</summary>
public static class Jwk
{
    public static ECDsaSecurityKey NewKey() => new(ECDsa.Create(ECCurve.NamedCurves.nistP256)) { KeyId = Guid.NewGuid().ToString("N") };

    /// <summary>A key for post-quantum signatures. Skips the test where this computer has none: the image does not need it.</summary>
    public static MlDsaSecurityKey NewPostQuantumKey()
    {
        Assert.SkipUnless(MLDsa.IsSupported, "The cryptographic library has no ML-DSA.");
        return new(MLDsa.GenerateKey(MLDsaAlgorithm.MLDsa65)) { KeyId = Guid.NewGuid().ToString("N") };
    }

    public static JsonObject Public(MlDsaSecurityKey key)
        => new() { ["kty"] = "AKP", ["alg"] = key.MLDsa.Algorithm.Name, ["kid"] = key.KeyId, ["pub"] = Base64UrlEncoder.Encode(key.MLDsa.ExportMLDsaPublicKey()) };

    public static JsonObject Public(ECDsaSecurityKey key)
    {
        var point = key.ECDsa.ExportParameters(false).Q;
        return new() { ["kty"] = "EC", ["crv"] = "P-256", ["kid"] = key.KeyId, ["x"] = Base64UrlEncoder.Encode(point.X), ["y"] = Base64UrlEncoder.Encode(point.Y) };
    }

    /// <summary>The thumbprint of RFC 7638.</summary>
    public static string Thumbprint(ECDsaSecurityKey key)
    {
        var jwk = Public(key);
        return Base64UrlEncoder.Encode(SHA256.HashData(Encoding.UTF8.GetBytes($$"""{"crv":"P-256","kty":"EC","x":"{{jwk["x"]}}","y":"{{jwk["y"]}}"}""")));
    }

    /// <summary>The left half of the hash, as in <c>at_hash</c> and <c>c_hash</c>.</summary>
    public static string HalfHash(string value) => Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(value))[..16]);

    /// <summary>The same for tokens signed with ML-DSA, whose hash is SHAKE256.</summary>
    public static string PostQuantumHalfHash(string value) => Base64UrlEncoder.Encode(Shake256.HashData(Encoding.ASCII.GetBytes(value), 64)[..32]);

    /// <summary>A JWT signed by a client or an issuer: one minute of life and a <c>jti</c>.</summary>
    public static string Sign(SecurityKey key, string issuer, string audience, Dictionary<string, object> claims, string type = "JWT")
        => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddMinutes(1),
            TokenType = type,
            Claims = new Dictionary<string, object>(claims) { ["jti"] = Guid.NewGuid().ToString("N") },
            SigningCredentials = new SigningCredentials(key, key switch
            {
                SymmetricSecurityKey => SecurityAlgorithms.HmacSha256,
                MlDsaSecurityKey mldsa => mldsa.MLDsa.Algorithm.Name,
                _ => SecurityAlgorithms.EcdsaSha256
            })
        });

    /// <summary>A DPoP proof (RFC 9449) for a request.</summary>
    public static string Proof(ECDsaSecurityKey key, string method, Uri url, string? accessToken = null)
        => Proof(Public(key), new(new ECDsaSecurityKey(key.ECDsa), SecurityAlgorithms.EcdsaSha256), method, url, accessToken);

    /// <summary>A DPoP proof of a post-quantum key.</summary>
    public static string Proof(MlDsaSecurityKey key, string method, Uri url, string? accessToken = null)
        => Proof(Public(key), new(new MlDsaSecurityKey(key.MLDsa), key.MLDsa.Algorithm.Name), method, url, accessToken);

    private static string Proof(JsonObject jwk, SigningCredentials credentials, string method, Uri url, string? accessToken)
    {
        var claims = new Dictionary<string, object> { ["jti"] = Guid.NewGuid().ToString("N"), ["htm"] = method, ["htu"] = url.ToString() };
        if (accessToken != null)
        {
            claims["ath"] = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(accessToken)));
        }

        jwk.Remove("kid");
        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            IssuedAt = DateTime.UtcNow,
            TokenType = "dpop+jwt",
            Claims = claims,
            AdditionalHeaderClaims = new Dictionary<string, object> { ["jwk"] = jwk.ToDictionary(p => p.Key, p => (object)p.Value!.ToString()) },
            // A key without an id: the proof carries the key itself.
            SigningCredentials = credentials
        });
    }
}
