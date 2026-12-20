// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>
/// Queries over one kind of item. The expressions run in the database, so they can only use what MongoDB and the
/// relational databases both translate: comparisons, <c>Contains</c> and <c>Any</c> over lists, orders, pages,
/// projections and groups. A search that needs more has a method of its own in the interface of the item.
/// </summary>
public interface IReadRepository<T>
    where T : class
{
    Task<T?> FindAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken);

    Task<bool> AnyAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken);

    Task<long> CountAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken);

    Task<List<TResult>> ListAsync<TResult>(Func<IQueryable<T>, IQueryable<TResult>> query, CancellationToken cancellationToken);
}
