// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Interaction;

/// <summary>
/// Interface for the return URL parser
/// </summary>
public interface IReturnUrlParser
{
    /// <summary>
    /// Parses a return URL.
    /// </summary>
    /// <param name="returnUrl">The return URL.</param>
    /// <returns></returns>
    Task<AuthorizationRequest?> ParseAsync(string returnUrl);

    /// <summary>
    /// Determines whether the return URL is valid.
    /// </summary>
    /// <param name="returnUrl">The return URL.</param>
    /// <returns>
    ///   <c>true</c> if the return URL is valid; otherwise, <c>false</c>.
    /// </returns>
    bool IsValidReturnUrl(string returnUrl);
}
