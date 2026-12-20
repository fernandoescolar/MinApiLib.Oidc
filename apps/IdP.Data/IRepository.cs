// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>Reads and writes one kind of item, whole.</summary>
public interface IRepository<T> : IReadRepository<T>
    where T : class
{
    /// <exception cref="DuplicateKeyException">There is an item with that key or unique name.</exception>
    Task InsertAsync(T item, CancellationToken cancellationToken);

    /// <exception cref="DuplicateKeyException">There is another item with that unique name.</exception>
    Task ReplaceAsync(T item, CancellationToken cancellationToken);

    /// <summary>Deletes the items; answers how many there were.</summary>
    Task<long> DeleteAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken);
}
