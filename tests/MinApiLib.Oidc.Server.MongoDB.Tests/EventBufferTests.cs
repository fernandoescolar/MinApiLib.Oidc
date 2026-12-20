// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.MongoDB.Tests;

public class EventBufferTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_failed_batch_is_reported_and_the_next_batches_are_still_flushed()
    {
        await using var buffer = new RecordingBuffer(maxBatchSize: 2, failFirst: true);

        foreach (var i in Enumerable.Range(1, 6))
        {
            Assert.True(buffer.TrySend(i));
        }

        await buffer.CompleteAsync(Cancellation);

        Assert.Equal([1, 2], Assert.Single(buffer.Failed));
        Assert.Equal([[3, 4], [5, 6]], buffer.Flushed);
    }

    [Fact]
    public async Task Batches_are_flushed_one_at_a_time_and_in_order()
    {
        await using var buffer = new RecordingBuffer(maxBatchSize: 1, flushDelay: TimeSpan.FromMilliseconds(10));

        foreach (var i in Enumerable.Range(1, 10))
        {
            buffer.TrySend(i);
        }

        await buffer.CompleteAsync(Cancellation);

        Assert.Equal(Enumerable.Range(1, 10), buffer.Flushed.Select(batch => Assert.Single(batch)));
        Assert.Equal(1, buffer.MaxConcurrentFlushes);
    }

    [Fact]
    public async Task Completing_flushes_a_partial_batch_and_refuses_new_items()
    {
        await using var buffer = new RecordingBuffer(maxBatchSize: 100);
        buffer.TrySend(1);

        await buffer.CompleteAsync(Cancellation);

        Assert.Equal([[1]], buffer.Flushed);
        Assert.False(buffer.TrySend(2));
        await buffer.CompleteAsync(Cancellation);
    }

    private sealed class RecordingBuffer(int maxBatchSize, bool failFirst = false, TimeSpan flushDelay = default)
        : EventBuffer<int>(TimeSpan.FromHours(1), maxBatchSize)
    {
        private int _running;
        private bool _failed;

        public List<int[]> Flushed { get; } = [];

        public List<int[]> Failed { get; } = [];

        public int MaxConcurrentFlushes { get; private set; }

        protected override async Task FlushAsync(IReadOnlyList<int> batch)
        {
            var running = Interlocked.Increment(ref _running);
            MaxConcurrentFlushes = Math.Max(MaxConcurrentFlushes, running);
            try
            {
                if (flushDelay > TimeSpan.Zero)
                {
                    await Task.Delay(flushDelay);
                }

                if (failFirst && !_failed)
                {
                    _failed = true;
                    throw new InvalidOperationException("The store is down.");
                }

                Flushed.Add([.. batch]);
            }
            finally
            {
                Interlocked.Decrement(ref _running);
            }
        }

        protected override void OnFlushFailed(Exception exception, IReadOnlyList<int> batch) => Failed.Add([.. batch]);
    }
}
