// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

[assembly: AssemblyFixture(typeof(MinApiLib.Oidc.Redis.Tests.RedisFixture))]

namespace MinApiLib.Oidc.Redis.Tests;

/// <summary>
/// One Redis container for the test run. Each test uses its own <c>InstanceName</c>, so their keys do not mix.
/// </summary>
public sealed class RedisFixture : IAsyncLifetime
{
    private readonly RedisContainer _container = new RedisBuilder("redis:8.0").Build();

    public string ConnectionString => _container.GetConnectionString();

    public ValueTask InitializeAsync() => new(_container.StartAsync());

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    /// <summary>
    /// The services of one instance of an application: the Redis distributed cache and the replay caches, with a
    /// connection of their own.
    /// </summary>
    public ServiceProvider CreateInstance(string instanceName, Action<RedisCacheOptions>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = ConnectionString;
            options.InstanceName = instanceName;
            configure?.Invoke(options);
        });
        services.AddOidcServer().AddRedisReplayCache();
        services.AddRedisDPoPReplayCache();
        return services.BuildServiceProvider();
    }

    /// <summary>A connection of the test's own, to look at the keys.</summary>
    public Task<ConnectionMultiplexer> ConnectAsync() => ConnectionMultiplexer.ConnectAsync(ConnectionString);

    public static string NewInstanceName() => "test-" + Guid.NewGuid().ToString("N") + ":";
}
