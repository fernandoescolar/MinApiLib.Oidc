// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Configuration;

/// <summary>
/// Caching options.
/// </summary>
public class CachingOptions
{
    private static readonly TimeSpan Default = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Gets or sets the client store expiration.
    /// </summary>
    /// <value>
    /// The client store expiration.
    /// </value>
    public TimeSpan ClientStoreExpiration { get; set; } = Default;

    /// <summary>
    /// Gets or sets the scope store expiration.
    /// </summary>
    /// <value>
    /// The scope store expiration.
    /// </value>
    public TimeSpan ResourceStoreExpiration { get; set; } = Default;

    /// <summary>
    /// Gets or sets the CORS origin expiration.
    /// </summary>
    public TimeSpan CorsExpiration { get; set; } = Default;
}
