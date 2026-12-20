// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal class EfRepository<T>(IDbContextFactory<IdPDbContext> contexts) : IRepository<T>
    where T : class
{
    protected IDbContextFactory<IdPDbContext> Contexts { get; } = contexts;

    public async Task<T?> FindAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        // Every filter is by a key or a unique value, so there is at most one, and no order is needed.
        return (await Query(context).Where(filter).ToListAsync(cancellationToken)).FirstOrDefault();
    }

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<T>().AnyAsync(filter, cancellationToken);
    }

    public async Task<long> CountAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<T>().LongCountAsync(filter, cancellationToken);
    }

    public async Task<List<TResult>> ListAsync<TResult>(Func<IQueryable<T>, IQueryable<TResult>> query, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return await query(Query(context)).ToListAsync(cancellationToken);
    }

    public virtual async Task InsertAsync(T item, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        context.Add(item);
        await context.SaveAsync(cancellationToken);
    }

    public async Task ReplaceAsync(T item, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        context.Update(item);
        try
        {
            await context.SaveAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Somebody deleted it in between: there is nothing to replace, as in MongoDB.
        }
    }

    public async Task<long> DeleteAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<T>().Where(filter).ExecuteDeleteAsync(cancellationToken);
    }

    protected static IQueryable<T> Query(IdPDbContext context) => context.Set<T>().AsNoTracking().AsSplitQuery();

    /// <summary>
    /// Changes many items in memory and saves them together. Starts again when one was changed in between, so no change
    /// is lost. Answers how many there were.
    /// </summary>
    protected async Task<long> ChangeAsync(Expression<Func<T, bool>> filter, Action<T> change, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
            var items = await context.Set<T>().AsSplitQuery().Where(filter).ToListAsync(cancellationToken);
            items.ForEach(change);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return items.Count;
            }
            catch (DbUpdateConcurrencyException) when (attempt < 5)
            {
                await Task.Delay(Random.Shared.Next(10, 50), cancellationToken);
            }
        }
    }
}
