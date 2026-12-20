// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Infrastructure;

/// <summary>
/// Abstract interface to model data caching
/// </summary>
/// <typeparam name="T">The data type to be cached</typeparam>
public interface ICache<T>
    where T : class
{
    /// <summary>
    /// Gets the cached data based upon a key index.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The cached item, or <c>null</c> if no item matches the key.</returns>
    Task<T?> GetAsync(string key);

    /// <summary>
    /// Caches the data based upon a key
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="item">The item.</param>
    /// <param name="expiration">The expiration.</param>
    /// <returns></returns>
    Task SetAsync(string key, T item, TimeSpan expiration);
}
