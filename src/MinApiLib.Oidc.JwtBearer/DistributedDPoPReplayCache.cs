// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.JwtBearer;

/// <summary>
/// An <see cref="IDPoPReplayCache"/> on <see cref="IDistributedCache"/>, such as Redis, for APIs that run on several
/// instances. Register it with <c>services.AddSingleton&lt;IDPoPReplayCache, DistributedDPoPReplayCache&gt;()</c>.
/// </summary>
/// <remarks>
/// Within a process a proof is accepted once, even by concurrent requests. <see cref="IDistributedCache"/> has no atomic
/// add: two instances that get the same proof at the same moment may both accept it. The proof is still bound to the
/// key, the request and the access token. On Redis, <c>AddRedisDPoPReplayCache()</c> of MinApiLib.Oidc.Redis closes
/// that gap with an atomic <c>SET NX</c>.
/// </remarks>
/// <param name="cache">The distributed cache.</param>
/// <param name="time">The clock.</param>
public sealed class DistributedDPoPReplayCache(IDistributedCache cache, TimeProvider time) : IDPoPReplayCache
{
    private const string Prefix = "MinApiLib.Oidc.JwtBearer.Replay:";
    private static readonly byte[] Marker = [1];

    private readonly ConcurrentDictionary<string, byte> _inFlight = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public async ValueTask<bool> TryAddAsync(string key, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);

        // Another request of this process is recording the same proof: this one is the replay.
        if (!_inFlight.TryAdd(key, 0))
        {
            return false;
        }

        try
        {
            if (await cache.GetAsync(Prefix + key, cancellationToken) != null)
            {
                return false;
            }

            var lifetime = expiresAt - time.GetUtcNow();
            if (lifetime > TimeSpan.Zero)
            {
                await cache.SetAsync(Prefix + key, Marker, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = lifetime }, cancellationToken);
            }

            return true;
        }
        finally
        {
            _inFlight.TryRemove(key, out _);
        }
    }
}
