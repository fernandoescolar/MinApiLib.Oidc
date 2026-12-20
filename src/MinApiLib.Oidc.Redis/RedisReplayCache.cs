// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Redis;

/// <summary>
/// The server's <see cref="IReplayCache"/> in Redis: a DPoP proof or a client assertion (<c>private_key_jwt</c>) is
/// accepted once, even when several instances of the server get it at the same moment. Register it with
/// <c>AddRedisReplayCache()</c>.
/// </summary>
/// <remarks>
/// It uses the connection of the Redis distributed cache (<c>AddStackExchangeRedisCache</c>) and its
/// <c>InstanceName</c>. <see cref="TryAddAsync"/> is one Redis <c>SET NX</c>, which is atomic.
/// </remarks>
public sealed class RedisReplayCache : IReplayCache
{
    private const string Prefix = "MinApiLib.Oidc.Server.Replay:";

    private readonly RedisReplayStore _store;

    /// <summary>
    /// Creates the cache.
    /// </summary>
    /// <param name="options">The options of the Redis distributed cache.</param>
    /// <param name="time">The clock.</param>
    public RedisReplayCache(IOptions<RedisCacheOptions> options, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(options);
        _store = new RedisReplayStore(options.Value, Prefix, time);
    }

    /// <inheritdoc/>
    public Task AddAsync(string purpose, string handle, DateTimeOffset expiration)
        => _store.AddAsync(purpose + handle, expiration);

    /// <inheritdoc/>
    public Task<bool> ExistsAsync(string purpose, string handle)
        => _store.ExistsAsync(purpose + handle);

    /// <inheritdoc/>
    public Task<bool> TryAddAsync(string purpose, string handle, DateTimeOffset expiration, CancellationToken cancellationToken = default)
        => _store.TryAddAsync(purpose + handle, expiration, cancellationToken);
}
