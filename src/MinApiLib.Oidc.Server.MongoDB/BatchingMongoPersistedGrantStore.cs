// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.MongoDB;

/// <summary>
/// Persisted grant store that writes some grant types to MongoDB in batches, with one bulk write per batch.
/// </summary>
/// <remarks>
/// <para>
/// A batched grant waits in <see cref="_pending"/> until its batch is written, so this instance reads it from there.
/// Every other operation goes to <see cref="MongoPersistedGrantStore"/> at once.
/// </para>
/// <para>
/// Writing a batch and removing grants take <see cref="_writes"/>, so a grant removed while its batch is queued, or
/// being written, is not written back afterwards. A batch writes only the grants still pending as the same copy.
/// </para>
/// <para>
/// When the host stops, the queued batches are written before MongoDB is closed. A grant stored after that is
/// written at once.
/// </para>
/// </remarks>
internal sealed partial class BatchingMongoPersistedGrantStore : EventBuffer<PersistedGrant>, IPersistedGrantStore, IHostedService
{
    private readonly OidcServerMongoContext _context;
    private readonly MongoPersistedGrantStore _store;
    private readonly HashSet<string> _grantTypes;
    private readonly ILogger<BatchingMongoPersistedGrantStore> _logger;
    private readonly ConcurrentDictionary<string, PersistedGrant> _pending = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _writes = new(1, 1);

    public BatchingMongoPersistedGrantStore(
        OidcServerMongoContext context,
        GrantWriteBatchingOptions options,
        ILogger<BatchingMongoPersistedGrantStore> logger,
        IScheduler? scheduler = null)
        : base(options.MaxDelay, options.MaxBatchSize, scheduler)
    {
        _context = context;
        _store = new MongoPersistedGrantStore(context);
        _grantTypes = new HashSet<string>(options.GrantTypes, StringComparer.Ordinal);
        _logger = logger;
    }

    /// <summary>
    /// The number of grants waiting to be written.
    /// </summary>
    internal int PendingCount => _pending.Count;

    public async Task StoreAsync(PersistedGrant grant)
    {
        ArgumentNullException.ThrowIfNull(grant);

        if (!_grantTypes.Contains(grant.Type))
        {
            await _store.StoreAsync(grant).ConfigureAwait(false);
            return;
        }

        // A copy, so that changing the caller's object after this call does not change what is written.
        var copy = Copy(grant);
        _pending[copy.Key] = copy;
        if (TrySend(copy))
        {
            return;
        }

        // The host is stopping: write it now, after any batch that still holds an older copy.
        await _writes.WaitAsync().ConfigureAwait(false);
        try
        {
            _pending.TryRemove(copy.Key, out _);
            await _store.StoreAsync(copy).ConfigureAwait(false);
        }
        finally
        {
            _writes.Release();
        }
    }

    public Task<PersistedGrant?> GetAsync(string key)
        => _pending.TryGetValue(key, out var pending)
            ? Task.FromResult<PersistedGrant?>(Copy(pending))
            : _store.GetAsync(key);

    public async Task<IEnumerable<PersistedGrant>> GetAllAsync(PersistedGrantFilter filter)
    {
        filter.Validate();

        // Under the lock, so that a batch written between the query and reading the pending grants is not missed,
        // and a grant removed meanwhile does not come back.
        await _writes.WaitAsync().ConfigureAwait(false);
        try
        {
            var grants = (await _store.GetAllAsync(filter).ConfigureAwait(false)).ToDictionary(g => g.Key, StringComparer.Ordinal);
            foreach (var pending in _pending.Values.Where(g => Matches(g, filter)))
            {
                grants[pending.Key] = Copy(pending);
            }

            return grants.Values.ToList();
        }
        finally
        {
            _writes.Release();
        }
    }

    public async Task RemoveAsync(string key)
    {
        await _writes.WaitAsync().ConfigureAwait(false);
        try
        {
            _pending.TryRemove(key, out _);
            await _store.RemoveAsync(key).ConfigureAwait(false);
        }
        finally
        {
            _writes.Release();
        }
    }

    public async Task RemoveAllAsync(PersistedGrantFilter filter)
    {
        filter.Validate();

        await _writes.WaitAsync().ConfigureAwait(false);
        try
        {
            foreach (var pending in _pending.Values.Where(g => Matches(g, filter)))
            {
                _pending.TryRemove(new KeyValuePair<string, PersistedGrant>(pending.Key, pending));
            }

            await _store.RemoveAllAsync(filter).ConfigureAwait(false);
        }
        finally
        {
            _writes.Release();
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => CompleteAsync(cancellationToken);

    protected override async Task FlushAsync(IReadOnlyList<PersistedGrant> batch)
    {
        await _writes.WaitAsync().ConfigureAwait(false);
        try
        {
            // Only the latest copy of each grant, and only if it was not removed or stored again meanwhile.
            var grants = batch
                .Where(g => _pending.TryGetValue(g.Key, out var pending) && ReferenceEquals(pending, g))
                .ToList();
            if (grants.Count == 0)
            {
                return;
            }

            try
            {
                var writes = grants
                    .Select(g => new ReplaceOneModel<PersistedGrantDocument>(
                        Builders<PersistedGrantDocument>.Filter.Eq(d => d.Id, g.Key),
                        PersistedGrantDocument.From(g)) { IsUpsert = true })
                    .ToList();
                await _context.PersistedGrants.BulkWriteAsync(writes, new BulkWriteOptions { IsOrdered = false }).ConfigureAwait(false);
                BatchWritten(_logger, grants.Count);
            }
            finally
            {
                // Written or dropped: either way they are no longer pending, unless stored again meanwhile.
                foreach (var grant in grants)
                {
                    _pending.TryRemove(new KeyValuePair<string, PersistedGrant>(grant.Key, grant));
                }
            }
        }
        finally
        {
            _writes.Release();
        }
    }

    protected override void OnFlushFailed(Exception exception, IReadOnlyList<PersistedGrant> batch)
        => BatchFailed(_logger, exception, batch.Count);

    private static bool Matches(PersistedGrant grant, PersistedGrantFilter filter)
        => (string.IsNullOrWhiteSpace(filter.ClientId) || grant.ClientId == filter.ClientId)
            && (string.IsNullOrWhiteSpace(filter.SessionId) || grant.SessionId == filter.SessionId)
            && (string.IsNullOrWhiteSpace(filter.SubjectId) || grant.SubjectId == filter.SubjectId)
            && (string.IsNullOrWhiteSpace(filter.Type) || grant.Type == filter.Type);

    private static PersistedGrant Copy(PersistedGrant grant) => new()
    {
        Key = grant.Key,
        Type = grant.Type,
        SubjectId = grant.SubjectId,
        SessionId = grant.SessionId,
        ClientId = grant.ClientId,
        Description = grant.Description,
        CreationTime = grant.CreationTime,
        Expiration = grant.Expiration,
        ConsumedTime = grant.ConsumedTime,
        Data = grant.Data,
    };

    [LoggerMessage(0x7001, LogLevel.Debug, "Wrote a batch of {count} persisted grants to MongoDB")]
    private static partial void BatchWritten(ILogger logger, int count);

    [LoggerMessage(0x7002, LogLevel.Error, "Could not write a batch of {count} persisted grants to MongoDB; they are lost")]
    private static partial void BatchFailed(ILogger logger, Exception exception, int count);
}
