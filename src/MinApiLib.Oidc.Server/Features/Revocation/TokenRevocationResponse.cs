// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Revocation;

/// <summary>
/// Models a token revocation response
/// </summary>
public class TokenRevocationResponse
{
    /// <summary>
    /// Gets or sets a value indicating whether the token revocation was successful.
    /// </summary>
    /// <value>
    ///   <c>true</c> if success; otherwise, <c>false</c>.
    /// </value>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the type of the token that was revoked.
    /// </summary>
    /// <value>
    /// The type of the token.
    /// </value>
    public string? TokenType { get; set; }

    /// <summary>
    /// Gets or sets an error (if present).
    /// </summary>
    /// <value>
    /// The error.
    /// </value>
    public string? Error { get; set; }
}
