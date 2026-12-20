// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.DPoP;

/// <summary>
/// Default implementation of the replay cache using IDistributedCache
/// </summary>
/// <remarks>
/// <see cref="TryAddAsync"/> is atomic within a process. <see cref="IDistributedCache"/> has no atomic add, so when
/// several instances share a cache, two of them that get the same handle at the same moment may both accept it:
/// replace <see cref="IReplayCache"/> with an implementation that uses an atomic operation of the store, such as
/// <c>AddRedisReplayCache()</c> of MinApiLib.Oidc.Redis.
/// </remarks>
[RegisterInIServiceCollection(typeof(IReplayCache))]
public class DefaultReplayCache : IReplayCache
{
    private const string Prefix = nameof(DefaultReplayCache) + ":";

    // The handles being recorded in this process, by cache. The service is transient, so the set cannot be a field.
    private static readonly ConditionalWeakTable<IDistributedCache, ConcurrentDictionary<string, byte>> InFlight = new();

    private readonly IDistributedCache _cache;

    /// <summary>
    /// ctor
    /// </summary>
    /// <param name="cache"></param>
    public DefaultReplayCache(IDistributedCache cache)
    {
        _cache = cache;
    }

    /// <inheritdoc />
    public Task AddAsync(string purpose, string handle, DateTimeOffset expiration)
    {
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpiration = expiration
        };

        return _cache.SetAsync(Prefix + purpose + handle, [], options);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string purpose, string handle)
    {
        return (await _cache.GetAsync(Prefix + purpose + handle, default)) != null;
    }

    /// <inheritdoc />
    public async Task<bool> TryAddAsync(string purpose, string handle, DateTimeOffset expiration, CancellationToken cancellationToken = default)
    {
        var key = Prefix + purpose + handle;
        var inFlight = InFlight.GetValue(_cache, _ => new ConcurrentDictionary<string, byte>(StringComparer.Ordinal));

        // Another request of this process is recording the same handle: this one is the replay.
        if (!inFlight.TryAdd(key, 0))
        {
            return false;
        }

        try
        {
            if (await _cache.GetAsync(key, cancellationToken) != null)
            {
                return false;
            }

            await _cache.SetAsync(key, [], new DistributedCacheEntryOptions { AbsoluteExpiration = expiration }, cancellationToken);
            return true;
        }
        finally
        {
            inFlight.TryRemove(key, out _);
        }
    }
}
