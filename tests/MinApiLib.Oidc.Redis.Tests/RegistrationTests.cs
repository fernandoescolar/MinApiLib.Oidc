// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Redis.Tests;

public sealed class RegistrationTests(RedisFixture redis)
{
    [Fact]
    public async Task The_replay_caches_share_the_connection_of_the_distributed_cache()
    {
        var connections = 0;
        await using var instance = redis.CreateInstance(RedisFixture.NewInstanceName(), options =>
            options.ConnectionMultiplexerFactory = async () =>
            {
                Interlocked.Increment(ref connections);
                return await ConnectionMultiplexer.ConnectAsync(redis.ConnectionString);
            });

        await instance.GetRequiredService<IDistributedCache>().SetStringAsync("key", "value", TestContext.Current.CancellationToken);
        await instance.GetRequiredService<IReplayCache>().TryAddAsync("dpop-", "jti-1", DateTimeOffset.UtcNow.AddMinutes(5), TestContext.Current.CancellationToken);
        await instance.GetRequiredService<IDPoPReplayCache>().TryAddAsync("jti-1", DateTimeOffset.UtcNow.AddMinutes(5), TestContext.Current.CancellationToken);

        Assert.Equal("value", await instance.GetRequiredService<IDistributedCache>().GetStringAsync("key", TestContext.Current.CancellationToken));
        Assert.Equal(1, connections);
    }

    [Fact]
    public void Replaces_the_server_default_replay_cache()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddStackExchangeRedisCache(options => options.Configuration = redis.ConnectionString);
        services.AddOidcServer().AddRedisReplayCache().AddJwtBearerClientAuthentication();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<RedisReplayCache>(provider.GetRequiredService<IReplayCache>());
    }

    [Fact]
    public void Replaces_the_in_memory_DPoP_replay_cache_of_JwtBearer_registered_before_or_after()
    {
        var before = new ServiceCollection();
        before.AddStackExchangeRedisCache(options => options.Configuration = redis.ConnectionString);
        before.AddAuthentication().AddJwtBearer().AddDPoP();
        before.AddRedisDPoPReplayCache();

        var after = new ServiceCollection();
        after.AddStackExchangeRedisCache(options => options.Configuration = redis.ConnectionString);
        after.AddRedisDPoPReplayCache();
        after.AddAuthentication().AddJwtBearer().AddDPoP();

        using var first = before.BuildServiceProvider();
        using var second = after.BuildServiceProvider();

        Assert.IsType<RedisDPoPReplayCache>(first.GetRequiredService<IDPoPReplayCache>());
        Assert.IsType<RedisDPoPReplayCache>(second.GetRequiredService<IDPoPReplayCache>());
    }

    [Fact]
    public async Task Says_what_is_missing_without_a_Redis_configuration()
    {
        var services = new ServiceCollection();
        services.AddStackExchangeRedisCache(_ => { });
        services.AddRedisDPoPReplayCache();
        using var provider = services.BuildServiceProvider();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await provider.GetRequiredService<IDPoPReplayCache>().TryAddAsync("jti-1", DateTimeOffset.UtcNow.AddMinutes(5), TestContext.Current.CancellationToken));
        Assert.Contains("RedisCacheOptions.Configuration", error.Message, StringComparison.Ordinal);
    }
}
