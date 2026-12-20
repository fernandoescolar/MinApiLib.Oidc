// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.JwtBearer.Tests;

public sealed class ReplayCacheTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch.AddYears(56);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task In_memory_cache_accepts_a_proof_once_until_it_expires()
    {
        var clock = new Clock();
        var cache = new InMemoryDPoPReplayCache(clock);
        var ct = TestContext.Current.CancellationToken;

        Assert.True(await cache.TryAddAsync("a", clock.Now.AddMinutes(3), ct));
        Assert.False(await cache.TryAddAsync("a", clock.Now.AddMinutes(3), ct));
        Assert.True(await cache.TryAddAsync("b", clock.Now.AddMinutes(3), ct));

        clock.Now = clock.Now.AddMinutes(4);
        Assert.True(await cache.TryAddAsync("a", clock.Now.AddMinutes(3), ct));
    }

    [Fact]
    public async Task Distributed_cache_accepts_a_proof_once()
    {
        var cache = new DistributedDPoPReplayCache(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())), TimeProvider.System);
        var ct = TestContext.Current.CancellationToken;

        Assert.True(await cache.TryAddAsync("a", DateTimeOffset.UtcNow.AddMinutes(3), ct));
        Assert.False(await cache.TryAddAsync("a", DateTimeOffset.UtcNow.AddMinutes(3), ct));
    }

    [Fact]
    public async Task Distributed_cache_accepts_a_proof_once_from_concurrent_requests()
    {
        var cache = new DistributedDPoPReplayCache(new SlowCache(), TimeProvider.System);
        var ct = TestContext.Current.CancellationToken;

        var results = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => cache.TryAddAsync("a", DateTimeOffset.UtcNow.AddMinutes(3), ct).AsTask()));

        Assert.Single(results, accepted => accepted);
    }

    // Answers reads late, with the value as it was when asked, so that concurrent calls all read before any of them
    // writes.
    private sealed class SlowCache : IDistributedCache
    {
        private readonly MemoryDistributedCache _inner = new(Options.Create(new MemoryDistributedCacheOptions()));

        public byte[]? Get(string key) => _inner.Get(key);

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            var value = await _inner.GetAsync(key, token);
            await Task.Delay(50, token);
            return value;
        }

        public void Refresh(string key) => _inner.Refresh(key);

        public Task RefreshAsync(string key, CancellationToken token = default) => _inner.RefreshAsync(key, token);

        public void Remove(string key) => _inner.Remove(key);

        public Task RemoveAsync(string key, CancellationToken token = default) => _inner.RemoveAsync(key, token);

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _inner.Set(key, value, options);

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
            => _inner.SetAsync(key, value, options, token);
    }
}
