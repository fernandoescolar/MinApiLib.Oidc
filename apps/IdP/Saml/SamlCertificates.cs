// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>
/// The certificates that sign for the applications of SAML. Each request reads them from the database, so a new one is the
/// same in every instance at once.
/// </summary>
public sealed class SamlCertificates(IIdPDatabase db, IDataProtectionProvider dataProtection, IOptions<IdPOptions> options, TimeProvider clock)
{
    private readonly IDataProtector _protector = dataProtection.CreateProtector("IdP.SamlCertificate");
    private readonly ConcurrentDictionary<string, X509Certificate2> _loaded = new(StringComparer.Ordinal);

    /// <summary>All of them, the one that signs first. The first time, it creates one.</summary>
    public async Task<IReadOnlyList<SamlCertificateDocument>> ListAsync(CancellationToken cancellationToken)
    {
        var certificates = await ReadAsync(cancellationToken);
        if (certificates.All(c => c.ActivatedAt == null))
        {
            await CreateAsync(activate: true, cancellationToken);

            // If another instance did the same, both choose the same one.
            certificates = await ReadAsync(cancellationToken);
        }

        return certificates;
    }

    /// <summary>The one that signs, with its private key.</summary>
    public async Task<X509Certificate2> GetActiveAsync(CancellationToken cancellationToken) => Load((await ListAsync(cancellationToken))[0]);

    public X509Certificate2 Load(SamlCertificateDocument certificate)
        => _loaded.GetOrAdd(certificate.Id, _ => X509CertificateLoader.LoadPkcs12(_protector.Unprotect(Convert.FromBase64String(certificate.Pfx)), null));

    /// <summary>Whether it ends soon, or has ended.</summary>
    public bool EndsSoon(SamlCertificateDocument certificate)
        => certificate.ExpiresAt < clock.GetUtcNow().UtcDateTime.AddDays(options.Value.Saml.CertificateWarningDays);

    /// <summary>Creates a certificate. Without activating it, it is only in the metadata, for the applications to know it.</summary>
    public async Task<SamlCertificateDocument> CreateAsync(bool activate, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        using var key = RSA.Create(2048);
        var name = new X500DistinguishedNameBuilder();
        name.AddCommonName(options.Value.Name.Length > 64 ? options.Value.Name[..64] : options.Value.Name);
        var request = new CertificateRequest(name.Build(), key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        using var certificate = request.CreateSelfSigned(now.AddMinutes(-5), now.AddDays(options.Value.Saml.CertificateLifetimeDays));

        var document = new SamlCertificateDocument
        {
            Pfx = Convert.ToBase64String(_protector.Protect(certificate.Export(X509ContentType.Pfx))),
            Thumbprint = certificate.GetCertHashString(HashAlgorithmName.SHA256),
            CreatedAt = now.UtcDateTime,
            ExpiresAt = certificate.NotAfter.ToUniversalTime(),
            ActivatedAt = activate ? now.UtcDateTime : null
        };
        await db.SamlCertificates.InsertAsync(document, cancellationToken);
        return document;
    }

    /// <summary>Signs with this one from now on. The one before stays in the metadata until somebody deletes it.</summary>
    public Task ActivateAsync(SamlCertificateDocument certificate, CancellationToken cancellationToken)
    {
        certificate.ActivatedAt = clock.GetUtcNow().UtcDateTime;
        return db.SamlCertificates.ReplaceAsync(certificate, cancellationToken);
    }

    private async Task<List<SamlCertificateDocument>> ReadAsync(CancellationToken cancellationToken)
        => [.. (await db.SamlCertificates.ListAsync(certificates => certificates, cancellationToken))
            .OrderByDescending(c => c.ActivatedAt.HasValue)
            .ThenByDescending(c => c.ActivatedAt)
            .ThenByDescending(c => c.CreatedAt)
            .ThenBy(c => c.Id, StringComparer.Ordinal)];
}
