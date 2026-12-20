// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the Redis replay caches of MinApiLib.Oidc.
/// </summary>
public static class RedisReplayCacheExtensions
{
    /// <summary>
    /// Remembers the DPoP proofs and client assertions the server accepts in Redis, so each is accepted once across
    /// every instance. It shares the connection of the Redis distributed cache, which must be registered too.
    /// </summary>
    /// <param name="builder">The builder.</param>
    /// <returns>The builder.</returns>
    /// <example>
    /// <code>
    /// builder.Services.AddStackExchangeRedisCache(options =&gt;
    ///     options.Configuration = builder.Configuration.GetConnectionString("Redis"));
    /// builder.Services.AddOidcServer()
    ///     .AddRedisReplayCache();
    /// </code>
    /// </example>
    public static IOidcServerBuilder AddRedisReplayCache(this IOidcServerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        RedisConnection.AddTo(builder.Services);
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.Replace(ServiceDescriptor.Singleton<IReplayCache, RedisReplayCache>());

        return builder;
    }

    /// <summary>
    /// Remembers the DPoP proofs an API accepts in Redis, so each is accepted once across every instance. It shares the
    /// connection of the Redis distributed cache, which must be registered too.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <returns>The services.</returns>
    /// <example>
    /// <code>
    /// builder.Services.AddStackExchangeRedisCache(options =&gt;
    ///     options.Configuration = builder.Configuration.GetConnectionString("Redis"));
    /// builder.Services.AddRedisDPoPReplayCache();
    /// builder.Services.AddAuthentication().AddJwtBearer().AddDPoP();
    /// </code>
    /// </example>
    public static IServiceCollection AddRedisDPoPReplayCache(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        RedisConnection.AddTo(services);
        services.TryAddSingleton(TimeProvider.System);
        services.Replace(ServiceDescriptor.Singleton<IDPoPReplayCache, RedisDPoPReplayCache>());

        return services;
    }
}
