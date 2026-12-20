// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Redis;

/// <summary>
/// Makes the Redis distributed cache and the replay caches share one connection.
/// </summary>
/// <remarks>
/// <see cref="RedisCache"/> does not expose its connection, but it opens it through
/// <see cref="RedisCacheOptions.ConnectionMultiplexerFactory"/>. <see cref="Share"/> wraps that factory, or the
/// connection the options describe, so that every call returns the same connection; the replay caches call it too.
/// </remarks>
internal sealed class RedisConnection
{
    private readonly Lock _lock = new();
    private Task<IConnectionMultiplexer>? _connecting;

    /// <summary>Registers the sharing once, however many replay caches use it.</summary>
    public static void AddTo(IServiceCollection services)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(RedisConnection)))
        {
            return;
        }

        // One instance for every RedisCacheOptions built (IOptions, IOptionsMonitor...): all get the same connection.
        var connection = new RedisConnection();
        services.AddSingleton(connection);
        services.PostConfigure<RedisCacheOptions>(connection.Share);
    }

    /// <summary>Opens the connection of the cache, the one the replay caches share with it.</summary>
    public static Task<IConnectionMultiplexer> ConnectAsync(RedisCacheOptions options)
        => options.ConnectionMultiplexerFactory?.Invoke()
            ?? throw new InvalidOperationException("No Redis connection: register the cache with AddStackExchangeRedisCache.");

    private void Share(RedisCacheOptions options)
    {
        var connect = options.ConnectionMultiplexerFactory ?? (() => OpenAsync(options));
        options.ConnectionMultiplexerFactory = () => GetAsync(connect);
    }

    // The same connection on every call. A failed attempt is not kept, so the next call tries again, as RedisCache does.
    private Task<IConnectionMultiplexer> GetAsync(Func<Task<IConnectionMultiplexer>> connect)
    {
        lock (_lock)
        {
            if (_connecting is null || _connecting.IsFaulted || _connecting.IsCanceled)
            {
                _connecting = connect();
            }

            return _connecting;
        }
    }

    private static async Task<IConnectionMultiplexer> OpenAsync(RedisCacheOptions options)
    {
        var configuration = options.ConfigurationOptions
            ?? (string.IsNullOrWhiteSpace(options.Configuration)
                ? throw new InvalidOperationException("No Redis connection: set RedisCacheOptions.Configuration or ConfigurationOptions.")
                : ConfigurationOptions.Parse(options.Configuration));

        return await ConnectionMultiplexer.ConnectAsync(configuration);
    }
}
