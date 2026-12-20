// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.DPoP;

/// <summary>
/// A key the client proves possession of with DPoP (RFC 9449): an EC P-256 key (<c>ES256</c>), an RSA key
/// (<c>PS256</c>) or, against quantum computers, an ML-DSA key (<c>ML-DSA-65</c>). Only its public part leaves the application, in the <c>jwk</c> header of each proof.
/// </summary>
public sealed class DPoPKey : IDisposable
{
    // Signature providers are not cached: they would keep a reference to the key after it is disposed, under an id
    // (the thumbprint) that a new instance of the same key shares.
    private static readonly CryptoProviderFactory UncachedProviders = new() { CacheSignatureProviders = false };

    private readonly IDisposable _key;
    private readonly Dictionary<string, string> _privateJwk;

    private DPoPKey(IDisposable key, SecurityKey securityKey, string algorithm, Dictionary<string, string> publicJwk, Dictionary<string, string> privateJwk)
    {
        _key = key;
        _privateJwk = privateJwk;
        securityKey.CryptoProviderFactory = UncachedProviders;
        SecurityKey = securityKey;
        Algorithm = algorithm;
        PublicJwk = publicJwk;
        Thumbprint = ComputeThumbprint(publicJwk);
    }

    /// <summary>Gets the signing algorithm of the proofs: <c>ES256</c>, <c>PS256</c> or one of ML-DSA.</summary>
    public string Algorithm { get; }

    /// <summary>Gets the key, to sign with.</summary>
    public SecurityKey SecurityKey { get; }

    /// <summary>Gets the public key as a JSON Web Key: the <c>jwk</c> header of the proofs.</summary>
    public IReadOnlyDictionary<string, string> PublicJwk { get; }

    /// <summary>
    /// Gets the JWK thumbprint (RFC 7638) of the public key: the value of <c>dpop_jkt</c> and of the <c>cnf.jkt</c>
    /// claim of the tokens bound to this key.
    /// </summary>
    public string Thumbprint { get; }

    /// <summary>Creates an EC P-256 key, for <c>ES256</c> proofs.</summary>
    public static DPoPKey CreateECDsa() => FromECDsa(ECDsa.Create(ECCurve.NamedCurves.nistP256));

    /// <summary>Creates an RSA key, for <c>PS256</c> proofs.</summary>
    /// <param name="keySize">The key size in bits. Defaults to 2048.</param>
    public static DPoPKey CreateRsa(int keySize = 2048) => FromRsa(RSA.Create(keySize));

    /// <summary>
    /// Creates an ML-DSA key (FIPS 204), for post-quantum proofs. They are much longer than the others: about 8 KB in the
    /// header of each request with <c>ML-DSA-65</c>.
    /// </summary>
    /// <param name="algorithm"><c>ML-DSA-44</c>, <c>ML-DSA-65</c> or <c>ML-DSA-87</c>.</param>
    /// <exception cref="PlatformNotSupportedException">The platform has no ML-DSA: see <see cref="MLDsa.IsSupported"/>.</exception>
    public static DPoPKey CreateMLDsa(string algorithm = SecurityAlgorithms.MlDsa65) => FromMLDsa(MLDsa.GenerateKey(MLDsaAlgorithmOf(algorithm)));

    /// <summary>
    /// Reads a key from a JSON Web Key with its private part, as written by <see cref="ToJwk"/>: an EC P-256 key, an
    /// RSA key or an ML-DSA key.
    /// </summary>
    /// <exception cref="ArgumentException">The JSON is not an EC P-256, RSA or ML-DSA private key.</exception>
    public static DPoPKey FromJwk(string json)
    {
        ArgumentException.ThrowIfNullOrEmpty(json);

        Dictionary<string, string>? jwk;
        try
        {
            jwk = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("The DPoP key is not a JSON Web Key.", nameof(json), ex);
        }

        string Member(string name) => jwk!.TryGetValue(name, out var value) && !string.IsNullOrEmpty(value)
            ? value
            : throw new ArgumentException($"The DPoP key has no '{name}' member.", nameof(json));

        byte[] Bytes(string name) => Base64UrlEncoder.DecodeBytes(Member(name));

        switch (jwk?.GetValueOrDefault("kty"))
        {
            case "EC" when jwk.GetValueOrDefault("crv") == "P-256":
                return FromECDsa(ECDsa.Create(new ECParameters
                {
                    Curve = ECCurve.NamedCurves.nistP256,
                    D = Bytes("d"),
                    Q = new ECPoint { X = Bytes("x"), Y = Bytes("y") }
                }));
            case "RSA":
                var rsa = RSA.Create();
                rsa.ImportParameters(new RSAParameters
                {
                    Modulus = Bytes("n"),
                    Exponent = Bytes("e"),
                    D = Bytes("d"),
                    P = Bytes("p"),
                    Q = Bytes("q"),
                    DP = Bytes("dp"),
                    DQ = Bytes("dq"),
                    InverseQ = Bytes("qi")
                });
                return FromRsa(rsa);
            case "AKP":
                // The private key is a seed that gives the public one, which can be left out.
                var key = FromMLDsa(MLDsa.ImportMLDsaPrivateSeed(MLDsaAlgorithmOf(Member("alg")), Bytes("priv")));
                if (jwk.TryGetValue("pub", out var pub) && pub != key.PublicJwk["pub"])
                {
                    key.Dispose();
                    throw new ArgumentException("The public part of the DPoP key is not the one of its private part.", nameof(json));
                }

                return key;
            default:
                throw new ArgumentException("The DPoP key must be an EC P-256, an RSA or an ML-DSA JSON Web Key.", nameof(json));
        }
    }

    /// <summary>
    /// Writes the key, with its private part, as a JSON Web Key. Keep it protected: whoever has it can use the tokens
    /// bound to it.
    /// </summary>
    public string ToJwk() => JsonSerializer.Serialize(_privateJwk);

    /// <inheritdoc />
    public void Dispose() => _key.Dispose();

    private static DPoPKey FromECDsa(ECDsa key)
    {
        var parameters = key.ExportParameters(includePrivateParameters: true);
        var publicJwk = new Dictionary<string, string>
        {
            ["kty"] = "EC",
            ["crv"] = "P-256",
            ["x"] = Base64UrlEncoder.Encode(parameters.Q.X),
            ["y"] = Base64UrlEncoder.Encode(parameters.Q.Y)
        };
        var privateJwk = new Dictionary<string, string>(publicJwk) { ["d"] = Base64UrlEncoder.Encode(parameters.D) };

        return new DPoPKey(key, new ECDsaSecurityKey(key), SecurityAlgorithms.EcdsaSha256, publicJwk, privateJwk);
    }

    private static DPoPKey FromRsa(RSA key)
    {
        var parameters = key.ExportParameters(includePrivateParameters: true);
        var publicJwk = new Dictionary<string, string>
        {
            ["kty"] = "RSA",
            ["n"] = Base64UrlEncoder.Encode(parameters.Modulus),
            ["e"] = Base64UrlEncoder.Encode(parameters.Exponent)
        };
        var privateJwk = new Dictionary<string, string>(publicJwk)
        {
            ["d"] = Base64UrlEncoder.Encode(parameters.D),
            ["p"] = Base64UrlEncoder.Encode(parameters.P),
            ["q"] = Base64UrlEncoder.Encode(parameters.Q),
            ["dp"] = Base64UrlEncoder.Encode(parameters.DP),
            ["dq"] = Base64UrlEncoder.Encode(parameters.DQ),
            ["qi"] = Base64UrlEncoder.Encode(parameters.InverseQ)
        };

        return new DPoPKey(key, new RsaSecurityKey(key), SecurityAlgorithms.RsaSsaPssSha256, publicJwk, privateJwk);
    }

    private static DPoPKey FromMLDsa(MLDsa key)
    {
        var publicJwk = new Dictionary<string, string>
        {
            ["kty"] = "AKP",
            ["alg"] = key.Algorithm.Name,
            ["pub"] = Base64UrlEncoder.Encode(key.ExportMLDsaPublicKey())
        };
        var privateJwk = new Dictionary<string, string>(publicJwk) { ["priv"] = Base64UrlEncoder.Encode(key.ExportMLDsaPrivateSeed()) };

        return new DPoPKey(key, new MlDsaSecurityKey(key), key.Algorithm.Name, publicJwk, privateJwk);
    }

    private static MLDsaAlgorithm MLDsaAlgorithmOf(string algorithm) => algorithm switch
    {
        SecurityAlgorithms.MlDsa44 => MLDsaAlgorithm.MLDsa44,
        SecurityAlgorithms.MlDsa65 => MLDsaAlgorithm.MLDsa65,
        SecurityAlgorithms.MlDsa87 => MLDsaAlgorithm.MLDsa87,
        _ => throw new ArgumentException($"{algorithm} is not an ML-DSA algorithm.", nameof(algorithm))
    };

    /// <summary>
    /// RFC 7638: the SHA-256 of the required members of the public key, in lexicographic order, without whitespace.
    /// </summary>
    public static string ComputeThumbprint(IReadOnlyDictionary<string, string> publicJwk)
    {
        var members = publicJwk["kty"] switch
        {
            "EC" => new[] { "crv", "kty", "x", "y" },
            "RSA" => ["e", "kty", "n"],
            "AKP" => ["alg", "kty", "pub"],
            var kty => throw new ArgumentException($"Unsupported key type '{kty}'.", nameof(publicJwk))
        };

        var canonical = "{" + string.Join(',', members.Select(m => $"\"{m}\":\"{publicJwk[m]}\"")) + "}";
        return Base64UrlEncoder.Encode(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
