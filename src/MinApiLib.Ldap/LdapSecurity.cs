// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap;

/// <summary>How the connection to the server is protected.</summary>
public enum LdapSecurity
{
    /// <summary>It is not: passwords travel in clear. Only for a trusted network.</summary>
    None,
    /// <summary>The connection starts in clear and changes to TLS before anything is sent, usually on port 389.</summary>
    StartTls,
    /// <summary>TLS from the start (LDAPS), usually on port 636.</summary>
    Ldaps
}
