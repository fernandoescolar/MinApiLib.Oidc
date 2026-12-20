// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>How to connect to a server.</summary>
public sealed class LdapClientOptions
{
    /// <summary>The name or address of the server. With TLS, its certificate must be for it.</summary>
    public required string Host { get; init; }

    /// <summary>The port, or 0 for the usual one: 636 with <see cref="LdapSecurity.Ldaps"/> and 389 otherwise.</summary>
    public int Port { get; init; }

    /// <summary>How the connection is protected. By default, TLS from the start.</summary>
    public LdapSecurity Security { get; init; } = LdapSecurity.Ldaps;

    /// <summary>How long to wait to connect, and for each answer. Defaults to 15 seconds.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// The certificates of the authorities to trust instead of the ones of the system, for servers with a private one.
    /// </summary>
    public X509Certificate2Collection? TrustedCertificates { get; init; }

    /// <summary>The longest message to accept, in bytes. Defaults to 10 MB.</summary>
    public int MaxMessageLength { get; init; } = 10 * 1024 * 1024;
}
