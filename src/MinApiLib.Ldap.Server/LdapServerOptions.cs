// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>The settings of the server.</summary>
public sealed class LdapServerOptions
{
    /// <summary>The name everything is under, such as <c>dc=example,dc=com</c>.</summary>
    public string BaseDn { get; set; } = "dc=example,dc=com";

    /// <summary>The address to listen on, or null for all of them.</summary>
    public IPAddress? Address { get; set; }

    /// <summary>The port that starts in clear and can change to TLS, or null for none. 0 is any free one.</summary>
    public int? Port { get; set; } = 389;

    /// <summary>The port that is TLS from the start, or null for none. It needs a <see cref="Certificate"/>.</summary>
    public int? TlsPort { get; set; }

    /// <summary>
    /// The certificate of the server. It is asked on each connection, so it can be renewed without a restart. Without it there
    /// is no TLS.
    /// </summary>
    public Func<SslStreamCertificateContext?>? Certificate { get; set; }

    /// <summary>
    /// Accepts passwords in connections that are not encrypted. Only for a trusted network: anybody in between reads them.
    /// </summary>
    public bool AllowPasswordsInClear { get; set; }

    /// <summary>The most entries of a page, and of a search without pages. Defaults to 1000.</summary>
    public int MaxPageSize { get; set; } = 1000;

    /// <summary>The most connections at once. Defaults to 1000.</summary>
    public int MaxConnections { get; set; } = 1000;

    /// <summary>The longest request, in bytes. Defaults to 256 KB.</summary>
    public int MaxMessageLength { get; set; } = 256 * 1024;

    /// <summary>How long a connection can be without requests. Defaults to 5 minutes.</summary>
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>The longest search, or page of one. Defaults to 30 seconds.</summary>
    public TimeSpan SearchTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
