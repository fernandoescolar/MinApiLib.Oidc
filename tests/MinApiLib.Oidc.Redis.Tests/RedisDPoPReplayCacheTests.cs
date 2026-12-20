// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Redis.Tests;

public sealed class RedisDPoPReplayCacheTests(RedisFixture redis)
{
    [Fact]
    public async Task Accepts_a_proof_once_across_instances_at_the_same_moment()
    {
        var instanceName = RedisFixture.NewInstanceName();
        await using var first = redis.CreateInstance(instanceName);
        await using var second = redis.CreateInstance(instanceName);
        var caches = new[] { first.GetRequiredService<IDPoPReplayCache>(), second.GetRequiredService<IDPoPReplayCache>() };
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            Task.Run(async () => await caches[i % 2].TryAddAsync("thumbprint:jti-1", expiresAt, TestContext.Current.CancellationToken))));

        Assert.Single(results, accepted => accepted);
    }

    [Fact]
    public async Task Does_not_share_keys_with_the_server_cache()
    {
        await using var instance = redis.CreateInstance(RedisFixture.NewInstanceName());
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        Assert.True(await instance.GetRequiredService<IReplayCache>().TryAddAsync("", "jti-1", expiresAt, TestContext.Current.CancellationToken));
        Assert.True(await instance.GetRequiredService<IDPoPReplayCache>().TryAddAsync("jti-1", expiresAt, TestContext.Current.CancellationToken));
    }
}
