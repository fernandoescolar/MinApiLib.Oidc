// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>Reads a certificate with its private key and its chain from PEM or PFX files.</summary>
public static class CertificateFiles
{
    public static X509Certificate2Collection Read(IdPOptions.CertificateOptions options, out X509Certificate2 certificate)
    {
        var path = options.Path!;
        var chain = new X509Certificate2Collection();
        if (X509Certificate2.GetCertContentType(path) == X509ContentType.Pfx)
        {
            chain.AddRange(X509CertificateLoader.LoadPkcs12CollectionFromFile(path, options.Password));
            certificate = chain.FirstOrDefault(c => c.HasPrivateKey) ?? throw new CryptographicException($"{path} has no private key.");
            return chain;
        }

        chain.ImportFromPemFile(path);
        using var pem = X509Certificate2.CreateFromPemFile(path, string.IsNullOrWhiteSpace(options.KeyPath) ? path : options.KeyPath);
        // Windows cannot use a key that is only in memory for TLS.
        certificate = X509CertificateLoader.LoadPkcs12(pem.Export(X509ContentType.Pfx), null);
        return chain;
    }
}
