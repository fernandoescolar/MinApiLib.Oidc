// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Ldap;

/// <summary>The options of the LDAP server, from the ones of this application.</summary>
public sealed class LdapServerSettings(IOptions<IdPOptions> options, LdapCertificate certificate) : IConfigureOptions<LdapServerOptions>
{
    public void Configure(LdapServerOptions server)
    {
        var settings = options.Value.Ldap;
        if (!certificate.IsConfigured && !settings.AllowPasswordsInClear)
        {
            throw new InvalidOperationException("The LDAP server needs a certificate (IdP:Ldap:Certificate:Path), or IdP:Ldap:AllowPasswordsInClear in a trusted network.");
        }

        server.BaseDn = settings.BaseDn;
        server.Address = string.IsNullOrWhiteSpace(settings.Address) ? null : IPAddress.Parse(settings.Address);
        server.Port = settings.Port;
        server.TlsPort = certificate.IsConfigured ? settings.TlsPort : null;
        server.Certificate = certificate.Get;
        server.AllowPasswordsInClear = settings.AllowPasswordsInClear;
    }
}
