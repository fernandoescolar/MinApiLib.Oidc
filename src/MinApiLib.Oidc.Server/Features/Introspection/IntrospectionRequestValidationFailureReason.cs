// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Introspection;

/// <summary>
/// Failure reasons for introspection request
/// </summary>
public enum IntrospectionRequestValidationFailureReason
{
    /// <summary>
    /// none
    /// </summary>
    None,

    /// <summary>
    /// missing token
    /// </summary>
    MissingToken,

    /// <summary>
    /// invalid token
    /// </summary>
    InvalidToken,

    /// <summary>
    /// invalid scope
    /// </summary>
    InvalidScope
}
