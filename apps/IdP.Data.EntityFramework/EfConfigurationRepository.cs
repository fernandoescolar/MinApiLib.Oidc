// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <param name="contexts">The contexts.</param>
/// <param name="byId">The row with that id.</param>
/// <param name="id">The id of a row, to order by it.</param>
/// <param name="read">The model of a row.</param>
/// <param name="write">Creates or replaces the row of a model; answers whether it was created.</param>
internal class EfConfigurationRepository<T, TEntity>(
    IDbContextFactory<IdPDbContext> contexts,
    Func<string, Expression<Func<TEntity, bool>>> byId,
    Expression<Func<TEntity, string>> id,
    Func<TEntity, T> read,
    Func<IdPDbContext, T, CancellationToken, Task<bool>> write) : IConfigurationRepository<T>
    where T : class
    where TEntity : class
{
    protected IDbContextFactory<IdPDbContext> Contexts { get; } = contexts;

    public async Task<T?> FindAsync(string id, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        var entity = await context.Set<TEntity>().AsNoTracking().SingleOrDefaultAsync(byId(id), cancellationToken);
        return entity == null ? null : read(entity);
    }

    public async Task<List<T>> ListAsync(CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return (await context.Set<TEntity>().AsNoTracking().OrderBy(id).ToListAsync(cancellationToken)).ConvertAll(e => read(e));
    }

    public async Task<bool> SaveAsync(T item, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return await write(context, item, cancellationToken);
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<TEntity>().Where(byId(id)).ExecuteDeleteAsync(cancellationToken) > 0;
    }
}
