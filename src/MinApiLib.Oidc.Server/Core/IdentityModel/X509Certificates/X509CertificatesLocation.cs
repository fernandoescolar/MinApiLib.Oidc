// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityModel 7.0.0 (https://github.com/IdentityModel/IdentityModel); modified for MinApiLib.Oidc.Server.

#pragma warning disable 1591

namespace MinApiLib.Oidc.Server.Core.IdentityModel.X509Certificates;

[EditorBrowsable(EditorBrowsableState.Never)]
public class X509CertificatesLocation
{
    private readonly StoreLocation _location;

    public X509CertificatesLocation(StoreLocation location)
    {
        _location = location;
    }

    public X509CertificatesName My => new X509CertificatesName(_location, StoreName.My);
    public X509CertificatesName AddressBook => new X509CertificatesName(_location, StoreName.AddressBook);
    public X509CertificatesName TrustedPeople => new X509CertificatesName(_location, StoreName.TrustedPeople);
    public X509CertificatesName TrustedPublisher => new X509CertificatesName(_location, StoreName.TrustedPublisher);
    public X509CertificatesName CertificateAuthority => new X509CertificatesName(_location, StoreName.CertificateAuthority);
}