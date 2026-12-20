// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Redis;

/// <summary>
/// Handles in Redis, one key each, that expire with the handle.
/// </summary>
/// <remarks>
/// <see cref="TryAddAsync"/> is one <c>SET key 1 PX lifetime NX</c> command. Redis runs commands one at a time, so of
/// two instances that record the same handle at the same moment, only one sets the key.
/// </remarks>
/// <param name="options">The options of the Redis distributed cache: its connection and its <c>InstanceName</c>.</param>
/// <param name="prefix">What the keys start with after the <c>InstanceName</c>.</param>
/// <param name="time">The clock.</param>
internal sealed class RedisReplayStore(RedisCacheOptions options, string prefix, TimeProvider time)
{
    private static readonly RedisValue Marker = 1;

    public async Task<bool> TryAddAsync(string handle, DateTimeOffset expiration, CancellationToken cancellationToken)
    {
        // An expired handle would be rejected anyway, so there is nothing to remember.
        var lifetime = expiration - time.GetUtcNow();
        if (lifetime <= TimeSpan.Zero)
        {
            return true;
        }

        var database = await GetDatabaseAsync(cancellationToken);
        return await database.StringSetAsync(Key(handle), Marker, lifetime, When.NotExists);
    }

    public async Task AddAsync(string handle, DateTimeOffset expiration)
    {
        var lifetime = expiration - time.GetUtcNow();
        if (lifetime > TimeSpan.Zero)
        {
            var database = await GetDatabaseAsync(default);
            await database.StringSetAsync(Key(handle), Marker, lifetime);
        }
    }

    public async Task<bool> ExistsAsync(string handle)
    {
        var database = await GetDatabaseAsync(default);
        return await database.KeyExistsAsync(Key(handle));
    }

    private async Task<IDatabase> GetDatabaseAsync(CancellationToken cancellationToken)
    {
        var connection = await RedisConnection.ConnectAsync(options).WaitAsync(cancellationToken);
        return connection.GetDatabase();
    }

    private RedisKey Key(string handle) => options.InstanceName + prefix + handle;
}
