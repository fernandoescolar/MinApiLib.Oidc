// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.MongoDB;

/// <summary>
/// Groups the items it is sent into batches, by time or by count, and flushes one batch at a time.
/// </summary>
/// <remarks>
/// <para>
/// A batch is flushed when it reaches <c>maxBatchSize</c> items or when <c>maxDelay</c> has passed since the
/// previous one, whichever comes first. Batches are flushed in order and never two at once.
/// </para>
/// <para>
/// <see cref="CompleteAsync"/> stops taking items and waits until every batch is flushed. After it,
/// <see cref="TrySend"/> answers <see langword="false"/>, so the caller can write the item itself.
/// </para>
/// </remarks>
/// <typeparam name="T">The type of the items.</typeparam>
internal abstract class EventBuffer<T> : IAsyncDisposable
{
    private readonly Subject<T> _items = new();
    private readonly Lock _gate = new();
    private readonly TaskCompletionSource _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly IDisposable _subscription;
    private bool _completed;

    protected EventBuffer(TimeSpan maxDelay, int maxBatchSize, IScheduler? scheduler = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxDelay, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxBatchSize, 1);

        _subscription = _items
            .Buffer(maxDelay, maxBatchSize, scheduler ?? DefaultScheduler.Instance)
            .Where(batch => batch.Count > 0)
            // FromAsync starts a flush only when Concat subscribes to it, which is after the previous flush ends.
            .Select(batch => Observable.FromAsync(() => FlushSafelyAsync(batch)))
            .Concat()
            .Subscribe(
                _ => { },
                error => _drained.TrySetException(error),
                () => _drained.TrySetResult());
    }

    /// <summary>
    /// Queues an item for the next batch.
    /// </summary>
    /// <returns><see langword="false"/> when the buffer is complete and the item was not queued.</returns>
    public bool TrySend(T item)
    {
        // Rx requires OnNext calls not to overlap, and the flag must not change between the check and the call.
        lock (_gate)
        {
            if (_completed)
            {
                return false;
            }

            _items.OnNext(item);
            return true;
        }
    }

    /// <summary>
    /// Stops taking items, flushes what is queued and waits for every batch.
    /// </summary>
    public Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (!_completed)
            {
                _completed = true;
                _items.OnCompleted();
            }
        }

        return _drained.Task.WaitAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await CompleteAsync().ConfigureAwait(false);
        _subscription.Dispose();
        _items.Dispose();
    }

    /// <summary>
    /// Writes a batch.
    /// </summary>
    protected abstract Task FlushAsync(IReadOnlyList<T> batch);

    /// <summary>
    /// Called when <see cref="FlushAsync"/> throws. The batch is not retried.
    /// </summary>
    protected abstract void OnFlushFailed(Exception exception, IReadOnlyList<T> batch);

    private async Task FlushSafelyAsync(IList<T> batch)
    {
        var items = batch.AsReadOnly();
        try
        {
            await FlushAsync(items).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // An exception here would end the subscription, and nothing would be flushed again.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            OnFlushFailed(exception, items);
        }
    }
}
