// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

#nullable enable

namespace MinApiLib.Oidc.Server.IntegrationTests.Core.DPoP;

public sealed class DefaultReplayCacheTests
{
    [Fact]
    public async Task Accepts_a_handle_once()
    {
        var cache = new DefaultReplayCache(new SlowCache());
        var ct = TestContext.Current.CancellationToken;

        Assert.True(await cache.TryAddAsync("purpose", "a", DateTimeOffset.UtcNow.AddMinutes(3), ct));
        Assert.False(await cache.TryAddAsync("purpose", "a", DateTimeOffset.UtcNow.AddMinutes(3), ct));
        Assert.True(await cache.TryAddAsync("purpose", "b", DateTimeOffset.UtcNow.AddMinutes(3), ct));
        Assert.True(await cache.ExistsAsync("purpose", "a"));
    }

    [Fact]
    public async Task Accepts_a_handle_once_from_concurrent_requests()
    {
        // Each request gets its own instance, as the service is transient, over the same cache.
        var shared = new SlowCache();
        var ct = TestContext.Current.CancellationToken;

        var results = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => new DefaultReplayCache(shared).TryAddAsync("purpose", "a", DateTimeOffset.UtcNow.AddMinutes(3), ct)));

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
