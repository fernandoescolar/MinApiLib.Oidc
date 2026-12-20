// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// Crypto helper
/// </summary>
public static class CryptoHelper
{
    /// <summary>
    /// Creates a new RSA security key.
    /// </summary>
    /// <returns></returns>
    public static RsaSecurityKey CreateRsaSecurityKey(int keySize = 2048)
    {
        return new RsaSecurityKey(RSA.Create(keySize))
        {
            KeyId = CryptoRandom.CreateUniqueId(16, CryptoRandom.OutputFormat.Hex)
        };
    }

    /// <summary>
    /// Creates a new ECDSA security key.
    /// </summary>
    /// <param name="curve">The name of the curve as defined in
    /// https://tools.ietf.org/html/rfc7518#section-6.2.1.1.</param>
    /// <returns></returns>
    public static ECDsaSecurityKey CreateECDsaSecurityKey(string curve = JsonWebKeyECTypes.P256)
    {
        return new ECDsaSecurityKey(ECDsa.Create(GetCurveFromCrvValue(curve)))
        {
            KeyId = CryptoRandom.CreateUniqueId(16, CryptoRandom.OutputFormat.Hex)
        };
    }

    /// <summary>
    /// Creates a new ML-DSA security key, for post-quantum signatures.
    /// </summary>
    /// <param name="algorithm">One of <see cref="OidcServerConstants.PostQuantumSigningAlgorithms"/>.</param>
    /// <exception cref="PlatformNotSupportedException">The platform has no ML-DSA.</exception>
    public static MlDsaSecurityKey CreateMLDsaSecurityKey(string algorithm = SecurityAlgorithms.MlDsa65)
    {
        return new MlDsaSecurityKey(MLDsa.GenerateKey(GetMLDsaAlgorithm(algorithm)))
        {
            KeyId = CryptoRandom.CreateUniqueId(16, CryptoRandom.OutputFormat.Hex)
        };
    }

    internal static MLDsaAlgorithm GetMLDsaAlgorithm(string algorithm)
    {
        return algorithm switch
        {
            SecurityAlgorithms.MlDsa44 => MLDsaAlgorithm.MLDsa44,
            SecurityAlgorithms.MlDsa65 => MLDsaAlgorithm.MLDsa65,
            SecurityAlgorithms.MlDsa87 => MLDsaAlgorithm.MLDsa87,
            _ => throw new ArgumentException($"{algorithm} is not an ML-DSA algorithm", nameof(algorithm)),
        };
    }

    /// <summary>The ML-DSA public key of a certificate, or null when its key is of another kind.</summary>
    internal static byte[]? GetMLDsaPublicKey(X509Certificate2 certificate)
    {
        if (!MLDsa.IsSupported)
        {
            return null;
        }

#pragma warning disable SYSLIB5006 // Experimental in .NET 10, stable in .NET 11.
        using var key = certificate.GetMLDsaPublicKey();
#pragma warning restore SYSLIB5006
        return key?.ExportMLDsaPublicKey();
    }

    /// <summary>The ML-DSA algorithm a key is for, or null when it is of another kind.</summary>
    internal static string? GetMLDsaAlgorithmName(SecurityKey key)
    {
        switch (key)
        {
            case MlDsaSecurityKey mldsa:
                return mldsa.MLDsa.Algorithm.Name;
            case Microsoft.IdentityModel.Tokens.JsonWebKey { Kty: JsonWebAlgorithmsKeyTypes.Akp } jwk:
                return jwk.Alg;
            case X509SecurityKey x509 when MLDsa.IsSupported:
#pragma warning disable SYSLIB5006 // Experimental in .NET 10, stable in .NET 11.
                using (var publicKey = x509.Certificate.GetMLDsaPublicKey())
#pragma warning restore SYSLIB5006
                {
                    return publicKey?.Algorithm.Name;
                }
            default:
                return null;
        }
    }

    internal static bool IsPostQuantum(string? algorithm)
        => OidcServerConstants.PostQuantumSigningAlgorithms.Contains(algorithm, StringComparer.Ordinal);

    /// <summary>
    /// Creates an RSA security key.
    /// </summary>
    /// <param name="parameters">The parameters.</param>
    /// <param name="id">The identifier.</param>
    /// <returns></returns>
    public static RsaSecurityKey CreateRsaSecurityKey(RSAParameters parameters, string id)
    {
        var key = new RsaSecurityKey(parameters)
        {
            KeyId = id
        };

        return key;
    }

    /// <summary>
    /// Creates the hash for the various hash claims (e.g. c_hash, at_hash or s_hash).
    /// </summary>
    /// <param name="value">The value to hash.</param>
    /// <param name="tokenSigningAlgorithm">The token signing algorithm</param>
    /// <returns></returns>
    public static string CreateHashClaimValue(string value, string tokenSigningAlgorithm)
    {
        var bytes = Encoding.ASCII.GetBytes(value);
        // ML-DSA names no hash: the OpenID Connect Token Hash Algorithm Implementer's Guide 1.0 gives it 64 octets of SHAKE256.
        var hash = IsPostQuantum(tokenSigningAlgorithm) ? Shake256.HashData(bytes, 64) : GetHashSize(tokenSigningAlgorithm) switch
        {
            256 => SHA256.HashData(bytes),
            384 => SHA384.HashData(bytes),
            _ => SHA512.HashData(bytes)
        };

        // The left half of the hash (OpenID Connect Core 1.0 section 3.1.3.6).
        return Base64Url.EncodeToString(hash.AsSpan(0, hash.Length / 2));
    }

    /// <summary>
    /// Returns the matching hashing algorithm for a token signing algorithm
    /// </summary>
    /// <param name="signingAlgorithm">The signing algorithm</param>
    /// <returns></returns>
    public static HashAlgorithm GetHashAlgorithmForSigningAlgorithm(string signingAlgorithm)
    {
        return GetHashSize(signingAlgorithm) switch
        {
            256 => SHA256.Create(),
            384 => SHA384.Create(),
            512 => SHA512.Create(),
            _ => throw new InvalidOperationException($"Invalid signing algorithm: {signingAlgorithm}"),
        };
    }

    // RS256, PS384, ES512... : the hash size is the numeric suffix of the JWA algorithm name.
    private static int GetHashSize(string signingAlgorithm)
    {
        ArgumentException.ThrowIfNullOrEmpty(signingAlgorithm);

        if (signingAlgorithm.EndsWith("256", StringComparison.Ordinal)) return 256;
        if (signingAlgorithm.EndsWith("384", StringComparison.Ordinal)) return 384;
        if (signingAlgorithm.EndsWith("512", StringComparison.Ordinal)) return 512;

        throw new InvalidOperationException($"Invalid signing algorithm: {signingAlgorithm}");
    }

    /// <summary>
    /// Returns the matching named curve for RFC 7518 crv value
    /// </summary>
    internal static ECCurve GetCurveFromCrvValue(string crv)
    {
        return crv switch
        {
            JsonWebKeyECTypes.P256 => ECCurve.NamedCurves.nistP256,
            JsonWebKeyECTypes.P384 => ECCurve.NamedCurves.nistP384,
            JsonWebKeyECTypes.P521 => ECCurve.NamedCurves.nistP521,
            _ => throw new InvalidOperationException($"Unsupported curve type of {crv}"),
        };
    }

    /// <summary>
    /// Return the matching RFC 7518 crv value for curve
    /// </summary>
    internal static string GetCrvValueFromCurve(ECCurve curve)
    {
        return curve.Oid.Value switch
        {
            CurveOids.P256 => JsonWebKeyECTypes.P256,
            CurveOids.P384 => JsonWebKeyECTypes.P384,
            CurveOids.P521 => JsonWebKeyECTypes.P521,
            _ => throw new InvalidOperationException($"Unsupported curve type of {curve.Oid.Value} - {curve.Oid.FriendlyName}"),
        };
    }

    internal static bool IsValidCurveForAlgorithm(ECDsaSecurityKey key, string algorithm)
    {
        var parameters = key.ECDsa.ExportParameters(false);

        if (algorithm == SecurityAlgorithms.EcdsaSha256 && parameters.Curve.Oid.Value != Constants.CurveOids.P256
            || algorithm == SecurityAlgorithms.EcdsaSha384 && parameters.Curve.Oid.Value != Constants.CurveOids.P384
            || algorithm == SecurityAlgorithms.EcdsaSha512 && parameters.Curve.Oid.Value != Constants.CurveOids.P521)
        {
            return false;
        }

        return true;
    }
    internal static bool IsValidCrvValueForAlgorithm(string crv)
    {
        return crv is JsonWebKeyECTypes.P256 or
                      JsonWebKeyECTypes.P384 or
                      JsonWebKeyECTypes.P521;
    }

    internal static string GetRsaSigningAlgorithmValue(OidcServerConstants.RsaSigningAlgorithm value)
    {
        return value switch
        {
            RsaSigningAlgorithm.RS256 => SecurityAlgorithms.RsaSha256,
            RsaSigningAlgorithm.RS384 => SecurityAlgorithms.RsaSha384,
            RsaSigningAlgorithm.RS512 => SecurityAlgorithms.RsaSha512,

            RsaSigningAlgorithm.PS256 => SecurityAlgorithms.RsaSsaPssSha256,
            RsaSigningAlgorithm.PS384 => SecurityAlgorithms.RsaSsaPssSha384,
            RsaSigningAlgorithm.PS512 => SecurityAlgorithms.RsaSsaPssSha512,
            _ => throw new ArgumentException("Invalid RSA signing algorithm value", nameof(value)),
        };
    }

    internal static string GetECDsaSigningAlgorithmValue(OidcServerConstants.ECDsaSigningAlgorithm value)
    {
        return value switch
        {
            ECDsaSigningAlgorithm.ES256 => SecurityAlgorithms.EcdsaSha256,
            ECDsaSigningAlgorithm.ES384 => SecurityAlgorithms.EcdsaSha384,
            ECDsaSigningAlgorithm.ES512 => SecurityAlgorithms.EcdsaSha512,
            _ => throw new ArgumentException("Invalid ECDsa signing algorithm value", nameof(value)),
        };
    }

    internal static X509Certificate2? FindCertificate(string name, StoreLocation location, NameType nameType)
    {
        X509Certificate2? certificate = null;

        if (location == StoreLocation.LocalMachine)
        {
            if (nameType == NameType.SubjectDistinguishedName)
            {
                certificate = X509.LocalMachine.My.SubjectDistinguishedName.Find(name, validOnly: false).FirstOrDefault();
            }
            else if (nameType == NameType.Thumbprint)
            {
                certificate = X509.LocalMachine.My.Thumbprint.Find(name, validOnly: false).FirstOrDefault();
            }
        }
        else
        {
            if (nameType == NameType.SubjectDistinguishedName)
            {
                certificate = X509.CurrentUser.My.SubjectDistinguishedName.Find(name, validOnly: false).FirstOrDefault();
            }
            else if (nameType == NameType.Thumbprint)
            {
                certificate = X509.CurrentUser.My.Thumbprint.Find(name, validOnly: false).FirstOrDefault();
            }
        }

        return certificate;
    }
}
