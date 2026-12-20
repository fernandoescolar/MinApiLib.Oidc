// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Interaction;

/// <summary>
/// Enum to model interaction authorization errors.
/// </summary>
public enum AuthorizationError
{
    /// <summary>
    /// Access denied
    /// </summary>
    AccessDenied,

    /// <summary>
    /// Interaction required
    /// </summary>
    InteractionRequired,

    /// <summary>
    /// Login required
    /// </summary>
    LoginRequired,

    /// <summary>
    /// Account selection required
    /// </summary>
    AccountSelectionRequired,

    /// <summary>
    /// Consent required
    /// </summary>
    ConsentRequired
}
