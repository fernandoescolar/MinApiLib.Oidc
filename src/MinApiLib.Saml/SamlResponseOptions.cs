// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>How a <see cref="SamlResponse"/> is protected. The assertion is always signed.</summary>
public sealed record SamlResponseOptions
{
    /// <summary>The certificate of the identity provider, with its private key.</summary>
    public required X509Certificate2 SigningCertificate { get; init; }

    /// <summary>Sign the response too, not only the assertion.</summary>
    public bool SignResponse { get; init; }

    /// <summary>The certificate of the application, to encrypt the assertion. <c>null</c> sends it in clear.</summary>
    public X509Certificate2? EncryptionCertificate { get; init; }

    /// <summary>How the assertion is encrypted.</summary>
    public SamlEncryptionAlgorithm EncryptionAlgorithm { get; init; }
}
