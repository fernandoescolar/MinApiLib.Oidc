// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>A certificate of this server for SAML, without its private key.</summary>
/// <param name="Active">Whether it is the one that signs.</param>
/// <param name="Next">Whether it has never signed, and waits for the applications to know it.</param>
/// <param name="EndsSoon">Whether it ends soon, or has ended.</param>
/// <param name="Pem">The certificate, for the applications that do not read the metadata.</param>
public sealed record SamlCertificateModel(string Id, string Thumbprint, DateTime CreatedAt, DateTime ExpiresAt, DateTime? ActivatedAt, bool Active, bool Next, bool EndsSoon, string Pem)
{
    public static SamlCertificateModel From(SamlCertificateDocument certificate, bool active, SamlCertificates certificates)
        => new(certificate.Id, certificate.Thumbprint, certificate.CreatedAt, certificate.ExpiresAt, certificate.ActivatedAt, active, certificate.ActivatedAt == null,
            certificates.EndsSoon(certificate), certificates.Load(certificate).ExportCertificatePem());
}
