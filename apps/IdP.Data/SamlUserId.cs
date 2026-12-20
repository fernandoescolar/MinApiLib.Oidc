// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>What identifies the user in the assertions of SAML (the <c>NameID</c>).</summary>
public enum SamlUserId
{
    /// <summary>An opaque value, different in each application, that does not change.</summary>
    Persistent,

    /// <summary>The e-mail address, once it is verified.</summary>
    Email,

    /// <summary>The user name.</summary>
    UserName,

    /// <summary>An opaque value that changes with each session.</summary>
    Transient
}
