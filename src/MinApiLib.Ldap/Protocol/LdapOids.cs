// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Protocol;

/// <summary>The identifiers of the controls and extended operations used here.</summary>
public static class LdapOids
{
    /// <summary>The control for paged results (RFC 2696).</summary>
    public const string PagedResults = "1.2.840.113556.1.4.319";

    /// <summary>The operation that changes the connection to TLS.</summary>
    public const string StartTls = "1.3.6.1.4.1.1466.20037";

    /// <summary>The operation that answers who the caller is (RFC 4532).</summary>
    public const string WhoAmI = "1.3.6.1.4.1.4203.1.11.3";

    /// <summary>The message of a server that closes the connection.</summary>
    public const string NoticeOfDisconnection = "1.3.6.1.4.1.1466.20036";

    /// <summary>The feature <c>+</c>, every operational attribute (RFC 3673).</summary>
    public const string AllOperationalAttributes = "1.3.6.1.4.1.4203.1.5.1";
}
