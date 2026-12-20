// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Ldap;

/// <summary>The certificate of the LDAP server, from its files. It is read again when they change, as a renewal does.</summary>
public sealed class LdapCertificate(IOptions<IdPOptions> options, ILogger<LdapCertificate> logger)
{
    private readonly IdPOptions.LdapCertificateOptions _options = options.Value.Ldap.Certificate;
    private readonly Lock _lock = new();
    private SslStreamCertificateContext? _context;
    private DateTime _readAt;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.Path);

    /// <summary>The certificate, or null when there is none.</summary>
    public SslStreamCertificateContext? Get()
    {
        if (!IsConfigured)
        {
            return null;
        }

        lock (_lock)
        {
            var changedAt = new[] { _options.Path!, _options.KeyPath }.Where(path => !string.IsNullOrWhiteSpace(path)).Max(path => File.GetLastWriteTimeUtc(path!));
            if (_context != null && changedAt == _readAt)
            {
                return _context;
            }

            try
            {
                _context = Read();
                _readAt = changedAt;
            }
            catch (Exception ex) when (_context != null && ex is (IOException or CryptographicException or UnauthorizedAccessException))
            {
                // Half-written files: the next connection tries again.
                logger.LogError(ex, "The new certificate of the LDAP server could not be read; the old one is still used");
            }

            return _context;
        }
    }

    private SslStreamCertificateContext Read()
    {
        var path = _options.Path!;
        var chain = new X509Certificate2Collection();
        X509Certificate2 certificate;
        if (X509Certificate2.GetCertContentType(path) == X509ContentType.Pfx)
        {
            chain.AddRange(X509CertificateLoader.LoadPkcs12CollectionFromFile(path, _options.Password));
            certificate = chain.FirstOrDefault(c => c.HasPrivateKey) ?? throw new CryptographicException($"{path} has no private key.");
        }
        else
        {
            chain.ImportFromPemFile(path);
            using var pem = X509Certificate2.CreateFromPemFile(path, string.IsNullOrWhiteSpace(_options.KeyPath) ? path : _options.KeyPath);
            // Windows cannot use a key that is only in memory for TLS.
            certificate = X509CertificateLoader.LoadPkcs12(pem.Export(X509ContentType.Pfx), null);
        }

        var issuers = new X509Certificate2Collection(chain.Where(c => c.Thumbprint != certificate.Thumbprint).ToArray());
        return SslStreamCertificateContext.Create(certificate, issuers, offline: true);
    }
}
