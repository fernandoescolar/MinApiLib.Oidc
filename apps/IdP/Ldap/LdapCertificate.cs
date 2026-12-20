// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Ldap;

/// <summary>The certificate of the LDAP server, from its files. It is read again when they change, as a renewal does.</summary>
public sealed class LdapCertificate(IOptions<IdPOptions> options, ILogger<LdapCertificate> logger)
{
    private readonly IdPOptions.CertificateOptions _options = options.Value.Ldap.Certificate;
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
        var chain = CertificateFiles.Read(_options, out var certificate);
        var issuers = new X509Certificate2Collection(chain.Where(c => c.Thumbprint != certificate.Thumbprint).ToArray());
        return SslStreamCertificateContext.Create(certificate, issuers, offline: true);
    }
}
