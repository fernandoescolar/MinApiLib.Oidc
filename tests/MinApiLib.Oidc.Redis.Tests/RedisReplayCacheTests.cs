// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Redis.Tests;

public sealed class RedisReplayCacheTests(RedisFixture redis)
{
    private static readonly DateTimeOffset InFiveMinutes = DateTimeOffset.UtcNow.AddMinutes(5);

    [Fact]
    public async Task Accepts_a_handle_once()
    {
        await using var instance = redis.CreateInstance(RedisFixture.NewInstanceName());
        var cache = instance.GetRequiredService<IReplayCache>();

        Assert.True(await cache.TryAddAsync("assertion-", "jti-1", InFiveMinutes, TestContext.Current.CancellationToken));
        Assert.False(await cache.TryAddAsync("assertion-", "jti-1", InFiveMinutes, TestContext.Current.CancellationToken));
        Assert.True(await cache.TryAddAsync("dpop-", "jti-1", InFiveMinutes, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Accepts_a_handle_once_across_instances_at_the_same_moment()
    {
        // Two instances of the server, each with its own connection, as on two machines.
        var instanceName = RedisFixture.NewInstanceName();
        await using var first = redis.CreateInstance(instanceName);
        await using var second = redis.CreateInstance(instanceName);
        var caches = new[] { first.GetRequiredService<IReplayCache>(), second.GetRequiredService<IReplayCache>() };

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            Task.Run(() => caches[i % 2].TryAddAsync("dpop-", "jti-1", InFiveMinutes, TestContext.Current.CancellationToken))));

        Assert.Single(results, accepted => accepted);
    }

    [Fact]
    public async Task Keeps_the_handle_in_a_key_of_the_instance_until_it_expires()
    {
        var instanceName = RedisFixture.NewInstanceName();
        await using var instance = redis.CreateInstance(instanceName);
        var cache = instance.GetRequiredService<IReplayCache>();

        await cache.TryAddAsync("dpop-", "jti-1", DateTimeOffset.UtcNow.AddMinutes(1), TestContext.Current.CancellationToken);

        await using var connection = await redis.ConnectAsync();
        var lifetime = await connection.GetDatabase().KeyTimeToLiveAsync(instanceName + "MinApiLib.Oidc.Server.Replay:dpop-jti-1");
        Assert.NotNull(lifetime);
        Assert.InRange(lifetime.Value, TimeSpan.FromSeconds(50), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Does_not_remember_an_expired_handle()
    {
        await using var instance = redis.CreateInstance(RedisFixture.NewInstanceName());
        var cache = instance.GetRequiredService<IReplayCache>();

        await cache.TryAddAsync("dpop-", "jti-1", DateTimeOffset.UtcNow.AddMinutes(-1), TestContext.Current.CancellationToken);

        Assert.False(await cache.ExistsAsync("dpop-", "jti-1"));
    }

    [Fact]
    public async Task Adds_and_finds_a_handle()
    {
        await using var instance = redis.CreateInstance(RedisFixture.NewInstanceName());
        var cache = instance.GetRequiredService<IReplayCache>();

        Assert.False(await cache.ExistsAsync("assertion-", "jti-1"));
        await cache.AddAsync("assertion-", "jti-1", InFiveMinutes);
        Assert.True(await cache.ExistsAsync("assertion-", "jti-1"));
    }
}
