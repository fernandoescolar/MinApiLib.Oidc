// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>What a client binds with.</summary>
/// <param name="dn">The distinguished name.</param>
/// <param name="password">The password, never empty.</param>
/// <param name="remoteAddress">The address of the client.</param>
public sealed class LdapCredentials(DistinguishedName dn, string password, IPAddress? remoteAddress)
{
    /// <summary>The distinguished name.</summary>
    public DistinguishedName Dn { get; } = dn;

    /// <summary>The password, never empty.</summary>
    public string Password { get; } = password;

    /// <summary>The address of the client.</summary>
    public IPAddress? RemoteAddress { get; } = remoteAddress;
}
