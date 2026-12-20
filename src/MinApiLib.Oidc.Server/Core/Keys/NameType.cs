// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// Describes the string so we know what to search for in certificate store
/// </summary>
public enum NameType
{
    /// <summary>
    /// subject distinguished name
    /// </summary>
    SubjectDistinguishedName,

    /// <summary>
    /// thumbprint
    /// </summary>
    Thumbprint
}
