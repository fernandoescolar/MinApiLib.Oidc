// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.AddClientSecret;

/// <summary>
/// The public keys a client signs with, for <c>private_key_jwt</c> and request objects: a JSON Web Key, or a certificate
/// in PEM or Base64. They are stored in the form the server reads.
/// </summary>
public static class PublicKey
{
    private const int MinimumRsaBits = 2048;
    private static readonly string[] PrivateMembers = ["d", "p", "q", "dp", "dq", "qi", "oth", "k", "priv"];

    public static bool IsType(string? type)
        => type is OidcServerConstants.SecretTypes.JsonWebKey or OidcServerConstants.SecretTypes.X509CertificateBase64;

    /// <summary>The value to store, or what is wrong with the key.</summary>
    public static (string? Value, string? Error) Read(string type, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (null, "Give the public key of the client.");
        }

        try
        {
            return type == OidcServerConstants.SecretTypes.JsonWebKey ? ReadJsonWebKey(value) : ReadCertificate(value);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or ArgumentException or CryptographicException or InvalidOperationException or PlatformNotSupportedException)
        {
            return (null, type == OidcServerConstants.SecretTypes.JsonWebKey
                ? "The value is not a JSON Web Key with a public RSA, EC or ML-DSA key."
                : "The value is not an X.509 certificate in PEM or Base64.");
        }
    }

    private static (string? Value, string? Error) ReadJsonWebKey(string json)
    {
        var key = JsonNode.Parse(json)!.AsObject();
        if (key.ContainsKey("keys"))
        {
            return (null, "Give one key, not a key set.");
        }

        if (PrivateMembers.Any(key.ContainsKey))
        {
            return (null, "The key has its private part. Give only the public one, and replace the key if others could see it.");
        }

        if (Text("use") is not (null or "sig"))
        {
            return (null, "The key is not for signing.");
        }

        string[] members;
        switch (Text("kty"))
        {
            case "RSA":
                using (var rsa = RSA.Create(new RSAParameters { Modulus = Bytes("n"), Exponent = Bytes("e") }))
                {
                    if (rsa.KeySize < MinimumRsaBits)
                    {
                        return (null, $"An RSA key has at least {MinimumRsaBits} bits.");
                    }
                }

                members = ["kty", "n", "e"];
                break;
            case "EC":
                var curve = Text("crv") switch
                {
                    "P-256" => ECCurve.NamedCurves.nistP256,
                    "P-384" => ECCurve.NamedCurves.nistP384,
                    "P-521" => ECCurve.NamedCurves.nistP521,
                    _ => throw new FormatException("Unknown curve.")
                };
                // Fails when the point is not on the curve.
                ECDsa.Create(new ECParameters { Curve = curve, Q = new ECPoint { X = Bytes("x"), Y = Bytes("y") } }).Dispose();
                members = ["kty", "crv", "x", "y"];
                break;
            case "AKP":
                var algorithm = Text("alg") switch
                {
                    SecurityAlgorithms.MlDsa44 => MLDsaAlgorithm.MLDsa44,
                    SecurityAlgorithms.MlDsa65 => MLDsaAlgorithm.MLDsa65,
                    SecurityAlgorithms.MlDsa87 => MLDsaAlgorithm.MLDsa87,
                    _ => throw new FormatException("Unknown algorithm.")
                };
                // Fails when the key does not have the length of the algorithm.
                MLDsa.ImportMLDsaPublicKey(algorithm, Bytes("pub")).Dispose();
                members = ["kty", "pub"];
                break;
            default:
                throw new FormatException("Unknown key type.");
        }

        // Only what the server uses, always in the same order, so the same key has the same fingerprint.
        var stored = new JsonObject();
        foreach (var member in (string[])[.. members, "kid", "alg", "use"])
        {
            if (Text(member) is { } text)
            {
                stored[member] = text;
            }
        }

        return (stored.ToJsonString(), null);

        string? Text(string member) => key[member]?.GetValue<string>();

        byte[] Bytes(string member) => Base64Url.DecodeFromChars(Text(member) ?? throw new FormatException($"Without {member}."));
    }

    private static (string? Value, string? Error) ReadCertificate(string value)
    {
        if (value.Contains("PRIVATE KEY-----", StringComparison.Ordinal))
        {
            return (null, "The value has a private key. Give only the certificate, and replace the key if others could see it.");
        }

        using var certificate = value.Contains("-----BEGIN", StringComparison.Ordinal)
            ? X509Certificate2.CreateFromPem(value)
            : X509CertificateLoader.LoadCertificate(Convert.FromBase64String(value));
        using var rsa = certificate.GetRSAPublicKey();
        using var ecdsa = certificate.GetECDsaPublicKey();
        using var mldsa = MLDsa.IsSupported ? certificate.GetMLDsaPublicKey() : null;
        if (rsa == null && ecdsa == null && mldsa == null)
        {
            return (null, "The certificate has no RSA, EC or ML-DSA key.");
        }

        return rsa is { KeySize: < MinimumRsaBits }
            ? (null, $"An RSA key has at least {MinimumRsaBits} bits.")
            : (Convert.ToBase64String(certificate.RawData), null);
    }
}
