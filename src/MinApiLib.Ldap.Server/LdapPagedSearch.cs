// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>A search and where it is. One with pages goes on in the next request of its connection.</summary>
internal sealed class LdapPagedSearch(AsyncServiceScope scope, LdapSearchRequest request, Func<CancellationToken, IAsyncEnumerable<LdapEntry>> entries) : IAsyncDisposable
{
    private readonly CancellationTokenSource _cancellation = new();
    private IAsyncEnumerator<LdapEntry>? _entries;

    /// <summary>What identifies it in the next request.</summary>
    public byte[] Cookie { get; } = RandomNumberGenerator.GetBytes(16);

    /// <summary>The entries sent in all the pages.</summary>
    public int Sent { get; set; }

    public LdapEntry Current => _entries!.Current;

    /// <summary>A page of another search cannot go on with this one.</summary>
    public bool IsFor(LdapSearchRequest other)
        => request.BaseDn == other.BaseDn && request.Scope == other.Scope && request.Filter.ToString() == other.Filter.ToString()
            && request.Attributes.SequenceEqual(other.Attributes);

    /// <summary>Gives time to a page; null is no limit, for the wait until the next one.</summary>
    public void SetTimeout(TimeSpan? timeout) => _cancellation.CancelAfter(timeout ?? Timeout.InfiniteTimeSpan);

    public async ValueTask<bool> MoveNextAsync(CancellationToken cancellationToken)
    {
        _entries ??= entries(_cancellation.Token).GetAsyncEnumerator(_cancellation.Token);
        await using var registration = cancellationToken.Register(_cancellation.Cancel);
        return await _entries.MoveNextAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_entries != null)
        {
            await _entries.DisposeAsync();
        }

        await scope.DisposeAsync();
        _cancellation.Dispose();
    }
}
