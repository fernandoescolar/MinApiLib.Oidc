// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.TokenServices;

/// <summary>
/// Allows inserting custom token validation logic
/// </summary>
public interface ICustomTokenValidator
{
    /// <summary>
    /// Custom validation logic for access tokens.
    /// </summary>
    /// <param name="result">The validation result so far.</param>
    /// <returns>The validation result</returns>
    Task<TokenValidationResult> ValidateAccessTokenAsync(TokenValidationResult result);

    /// <summary>
    /// Custom validation logic for identity tokens.
    /// </summary>
    /// <param name="result">The validation result so far.</param>
    /// <returns>The validation result</returns>
    Task<TokenValidationResult> ValidateIdentityTokenAsync(TokenValidationResult result);
}
