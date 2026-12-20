// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server.Tests;

public sealed class TestAuthenticator(TestDirectory directory) : ILdapAuthenticator
{
    public ValueTask<LdapIdentity?> AuthenticateAsync(LdapCredentials credentials, CancellationToken cancellationToken)
    {
        if (credentials.Password == "fail")
        {
            throw new LdapException(LdapResultCode.Unavailable);
        }

        var isApp = credentials.Dn.Equals(DistinguishedName.Parse(TestServer.AppDn));
        return new(credentials.Password == TestServer.Password ? new LdapIdentity(credentials.Dn.ToString(), OnlyOwnEntry: !isApp) : null);
    }

    public ValueTask<bool> IsValidAsync(LdapIdentity identity, CancellationToken cancellationToken) => new(!directory.Revoked);
}
