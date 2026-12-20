// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.MongoDB.Tests;

public sealed class BatchingPersistedGrantStoreTests(MongoFixture mongo) : IAsyncDisposable
{
    private static readonly DateTime Now = new(2027, 1, 15, 8, 0, 0, DateTimeKind.Utc);

    private readonly OidcServerMongoContext _context = mongo.CreateContext();
    private readonly List<BatchingMongoPersistedGrantStore> _stores = [];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask DisposeAsync()
    {
        foreach (var store in _stores)
        {
            await store.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_full_batch_is_written_and_meanwhile_the_grants_are_read_from_memory()
    {
        var store = Create(maxBatchSize: 3);

        await store.StoreAsync(Grant("a"));
        await store.StoreAsync(Grant("b"));

        Assert.Equal(0, await CountAsync());
        Assert.Equal("a", (await store.GetAsync("a"))?.Key);
        Assert.Equal(["a", "b"], (await store.GetAllAsync(new PersistedGrantFilter { SubjectId = "bob" })).Select(g => g.Key).Order());

        await store.StoreAsync(Grant("c"));

        await EventuallyAsync(async () => await CountAsync() == 3 && store.PendingCount == 0);
        Assert.Equal(["a", "b", "c"], (await store.GetAllAsync(new PersistedGrantFilter { SubjectId = "bob" })).Select(g => g.Key).Order());
    }

    [Fact]
    public async Task A_batch_is_written_after_the_delay()
    {
        var store = Create(maxDelay: TimeSpan.FromMilliseconds(100));

        await store.StoreAsync(Grant("a"));

        await EventuallyAsync(async () => await CountAsync() == 1 && store.PendingCount == 0);
    }

    [Fact]
    public async Task Grant_types_that_are_not_batched_are_written_at_once()
    {
        var store = Create();

        await store.StoreAsync(Grant("code", type: "authorization_code"));

        Assert.Equal(1, await CountAsync());
        Assert.Equal(0, store.PendingCount);
    }

    [Fact]
    public async Task A_grant_removed_before_its_batch_is_written_is_not_written()
    {
        var store = Create();
        await store.StoreAsync(Grant("a"));
        await store.StoreAsync(Grant("b", client: "spa"));
        await store.StoreAsync(Grant("c", client: "spa"));

        await store.RemoveAsync("a");
        await store.RemoveAllAsync(new PersistedGrantFilter { ClientId = "spa" });
        await store.StopAsync(Cancellation);

        Assert.Equal(0, await CountAsync());
        Assert.Null(await store.GetAsync("a"));
        Assert.Empty(await store.GetAllAsync(new PersistedGrantFilter { SubjectId = "bob" }));
    }

    [Fact]
    public async Task The_latest_copy_is_written_and_later_changes_to_the_caller_object_are_not()
    {
        var store = Create();
        var grant = Grant("a");

        await store.StoreAsync(grant);
        grant.ConsumedTime = Now.AddMinutes(5);
        await store.StoreAsync(grant);
        grant.Description = "changed after storing";

        var read = await store.GetAsync("a");
        read!.Description = "changed by a reader";
        await store.StopAsync(Cancellation);

        var written = await store.GetAsync("a");
        Assert.Equal(Now.AddMinutes(5), written?.ConsumedTime);
        Assert.Equal("laptop", written?.Description);
    }

    [Fact]
    public async Task Stopping_writes_the_queued_grants_and_later_grants_are_written_at_once()
    {
        var store = Create();
        await store.StoreAsync(Grant("a"));
        await store.StoreAsync(Grant("b"));

        await store.StopAsync(Cancellation);
        Assert.Equal(2, await CountAsync());

        await store.StoreAsync(Grant("c"));
        Assert.Equal(3, await CountAsync());
        Assert.Equal(0, store.PendingCount);
    }

    [Fact]
    public async Task Concurrent_writers_lose_no_grant()
    {
        var store = Create(maxBatchSize: 25, maxDelay: TimeSpan.FromMilliseconds(20));

        await Parallel.ForEachAsync(Enumerable.Range(0, 500), Cancellation, async (i, _) => await store.StoreAsync(Grant($"g{i}")));
        await store.StopAsync(Cancellation);

        Assert.Equal(500, await CountAsync());
        Assert.Equal(0, store.PendingCount);
    }

    [Fact]
    public async Task Enabling_batching_registers_one_store_that_is_also_a_hosted_service()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton(mongo.Client);
        services.AddOidcServer().AddMongoStores(options =>
        {
            options.DatabaseName = "test_" + Guid.NewGuid().ToString("N");
            options.GrantWriteBatching.Enabled = true;
        });
        await using var provider = services.BuildServiceProvider();

        var store = provider.GetRequiredService<IPersistedGrantStore>();

        Assert.IsType<BatchingMongoPersistedGrantStore>(store);
        Assert.Same(store, provider.GetRequiredService<IPersistedGrantStore>());
        Assert.Contains(provider.GetServices<IHostedService>(), service => ReferenceEquals(service, store));
    }

    [Fact]
    public async Task Without_batching_the_usual_store_is_registered()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton(mongo.Client);
        services.AddOidcServer().AddMongoStores();
        await using var provider = services.BuildServiceProvider();

        Assert.IsType<MongoPersistedGrantStore>(provider.GetRequiredService<IPersistedGrantStore>());
    }

    private BatchingMongoPersistedGrantStore Create(int maxBatchSize = 100, TimeSpan? maxDelay = null)
    {
        var options = new GrantWriteBatchingOptions
        {
            Enabled = true,
            MaxBatchSize = maxBatchSize,
            MaxDelay = maxDelay ?? TimeSpan.FromHours(1),
        };
        var store = new BatchingMongoPersistedGrantStore(_context, options, NullLogger<BatchingMongoPersistedGrantStore>.Instance);
        _stores.Add(store);
        return store;
    }

    private Task<long> CountAsync()
        => _context.PersistedGrants.CountDocumentsAsync(FilterDefinition<PersistedGrantDocument>.Empty, cancellationToken: Cancellation);

    private static async Task EventuallyAsync(Func<Task<bool>> condition)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        while (!await condition())
        {
            await Task.Delay(20, timeout.Token);
        }
    }

    private static PersistedGrant Grant(string key, string client = "web", string type = "refresh_token") => new()
    {
        Key = key,
        Type = type,
        SubjectId = "bob",
        SessionId = "s1",
        ClientId = client,
        Description = "laptop",
        CreationTime = Now,
        Expiration = Now.AddHours(1),
        Data = "{\"value\":1}"
    };
}
