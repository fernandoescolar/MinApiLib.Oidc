// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.DPoP;

/// <summary>
/// Interface for replay cache implementations
/// </summary>
public interface IReplayCache
{
    /// <summary>
    /// Adds a handle to the cache
    /// </summary>
    /// <param name="purpose"></param>
    /// <param name="handle"></param>
    /// <param name="expiration"></param>
    /// <returns></returns>
    Task AddAsync(string purpose, string handle, DateTimeOffset expiration);

    /// <summary>
    /// Checks if a cached handle exists
    /// </summary>
    /// <param name="purpose"></param>
    /// <param name="handle"></param>
    /// <returns></returns>
    Task<bool> ExistsAsync(string purpose, string handle);

    /// <summary>
    /// Records a handle unless it is already recorded, as one operation: of two concurrent calls with the same handle,
    /// only one succeeds.
    /// </summary>
    /// <param name="purpose">What the handle is for, such as DPoP proofs or client assertions.</param>
    /// <param name="handle">The handle, such as a <c>jti</c>.</param>
    /// <param name="expiration">When the handle can be forgotten.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="false"/> when the handle was already recorded: a replay.</returns>
    /// <remarks>
    /// This default implementation calls <see cref="ExistsAsync"/> and then <see cref="AddAsync"/>, so two concurrent
    /// calls can both succeed. Implement it with an atomic operation of your store, such as Redis <c>SET NX</c>.
    /// </remarks>
    async Task<bool> TryAddAsync(string purpose, string handle, DateTimeOffset expiration, CancellationToken cancellationToken = default)
    {
        if (await ExistsAsync(purpose, handle))
        {
            return false;
        }

        await AddAsync(purpose, handle, expiration);
        return true;
    }
}
