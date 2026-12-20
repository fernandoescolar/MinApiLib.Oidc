// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>Checks the name and the password of a bind. The host implements it.</summary>
public interface ILdapAuthenticator
{
    /// <summary>
    /// Who they are of, or null when they are wrong. Throw an <see cref="LdapException"/> to answer with another result, such
    /// as <see cref="LdapResultCode.Unavailable"/>. Limiting the wrong passwords is up to the implementation.
    /// </summary>
    /// <param name="credentials">The name and the password.</param>
    /// <param name="cancellationToken">Cancelled when the client leaves.</param>
    ValueTask<LdapIdentity?> AuthenticateAsync(LdapCredentials credentials, CancellationToken cancellationToken);

    /// <summary>
    /// Whether an identity still is. It is asked before each search, so a connection that stays open does not outlive an
    /// account that was deleted. By default it always is.
    /// </summary>
    /// <param name="identity">What <see cref="AuthenticateAsync"/> returned.</param>
    /// <param name="cancellationToken">Cancelled when the client leaves.</param>
    ValueTask<bool> IsValidAsync(LdapIdentity identity, CancellationToken cancellationToken) => new(true);
}
