// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.LocalApi;

/// <summary>
/// Context class for local API claims transformation
/// </summary>
public class ClaimsTransformationContext
{
    /// <summary>
    /// The principal
    /// </summary>
    public ClaimsPrincipal Principal { get; set; } = default!;

    /// <summary>
    /// the HTTP context
    /// </summary>
    public HttpContext HttpContext { get; internal set; } = default!;
}
