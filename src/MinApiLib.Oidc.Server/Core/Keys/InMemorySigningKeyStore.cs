// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// Keeps signing keys in memory. Keys are lost on restart, so use it only for tests and development.
/// </summary>
public class InMemorySigningKeyStore : ISigningKeyStore
{
    private readonly ConcurrentDictionary<string, SerializedKey> _keys = new();

    /// <inheritdoc/>
    public Task<IEnumerable<SerializedKey>> LoadKeysAsync() => Task.FromResult<IEnumerable<SerializedKey>>(_keys.Values.ToArray());

    /// <inheritdoc/>
    public Task StoreKeyAsync(SerializedKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        _keys[key.Id] = key;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task DeleteKeyAsync(string id)
    {
        _keys.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
