// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// Persists the signing keys of automatic key management. Every OidcServer instance must share it.
/// </summary>
public interface ISigningKeyStore
{
    /// <summary>
    /// Loads all keys.
    /// </summary>
    Task<IEnumerable<SerializedKey>> LoadKeysAsync();

    /// <summary>
    /// Stores a key, in the place of the one with the same identifier.
    /// </summary>
    /// <param name="key">The key.</param>
    Task StoreKeyAsync(SerializedKey key);

    /// <summary>
    /// Deletes a key.
    /// </summary>
    /// <param name="id">The key identifier.</param>
    Task DeleteKeyAsync(string id);
}
