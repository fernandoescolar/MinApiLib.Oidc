// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Security;

/// <summary>The algorithms of the signatures. SHA-1 is not one of them.</summary>
internal static class SamlAlgorithms
{
    public const string RsaSha256 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256";
    public const string Sha256 = "http://www.w3.org/2001/04/xmlenc#sha256";
    public const string ExclusiveCanonicalization = "http://www.w3.org/2001/10/xml-exc-c14n#";
    public const string EnvelopedSignature = "http://www.w3.org/2000/09/xmldsig#enveloped-signature";

    /// <summary>The smallest RSA key that is accepted, in bits.</summary>
    public const int MinimumKeySize = 2048;

    public static HashAlgorithmName? HashOf(string? signatureAlgorithm) => signatureAlgorithm switch
    {
        RsaSha256 => HashAlgorithmName.SHA256,
        "http://www.w3.org/2001/04/xmldsig-more#rsa-sha384" => HashAlgorithmName.SHA384,
        "http://www.w3.org/2001/04/xmldsig-more#rsa-sha512" => HashAlgorithmName.SHA512,
        _ => null
    };

    public static bool IsDigest(string? algorithm)
        => algorithm is Sha256 or "http://www.w3.org/2001/04/xmldsig-more#sha384" or "http://www.w3.org/2001/04/xmlenc#sha512";

    public static bool IsTransform(string? algorithm)
        => algorithm is EnvelopedSignature or ExclusiveCanonicalization or ExclusiveCanonicalization + "WithComments";

    /// <summary>The public key of the certificate, when it is one that SAML can trust.</summary>
    public static RSA? PublicKeyOf(X509Certificate2 certificate)
    {
        var key = certificate.GetRSAPublicKey();
        if (key is { KeySize: < MinimumKeySize })
        {
            key.Dispose();
            return null;
        }

        return key;
    }

    public static RSA PrivateKeyOf(X509Certificate2 certificate)
        => certificate.GetRSAPrivateKey() ?? throw new InvalidOperationException("The certificate has no RSA private key.");
}
