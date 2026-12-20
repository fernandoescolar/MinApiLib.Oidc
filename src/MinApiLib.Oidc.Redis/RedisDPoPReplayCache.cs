// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Redis;

/// <summary>
/// An <see cref="IDPoPReplayCache"/> in Redis, for APIs that validate DPoP proofs (<c>MinApiLib.Oidc.JwtBearer</c>) on
/// several instances: a proof is accepted once, even when two instances get it at the same moment. Register it with
/// <c>AddRedisDPoPReplayCache()</c>.
/// </summary>
/// <remarks>
/// It uses the connection of the Redis distributed cache (<c>AddStackExchangeRedisCache</c>) and its
/// <c>InstanceName</c>. <see cref="TryAddAsync"/> is one Redis <c>SET NX</c>, which is atomic.
/// </remarks>
public sealed class RedisDPoPReplayCache : IDPoPReplayCache
{
    private const string Prefix = "MinApiLib.Oidc.JwtBearer.Replay:";

    private readonly RedisReplayStore _store;

    /// <summary>
    /// Creates the cache.
    /// </summary>
    /// <param name="options">The options of the Redis distributed cache.</param>
    /// <param name="time">The clock.</param>
    public RedisDPoPReplayCache(IOptions<RedisCacheOptions> options, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(options);
        _store = new RedisReplayStore(options.Value, Prefix, time);
    }

    /// <inheritdoc/>
    public async ValueTask<bool> TryAddAsync(string key, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        return await _store.TryAddAsync(key, expiresAt, cancellationToken);
    }
}
