// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// The codes, refresh and reference tokens, consents, pushed requests and nonces, in the database.
/// </summary>
/// <typeparam name="TContext">The context with the tables of the server.</typeparam>
public class EfPersistedGrantStore<TContext> : IPersistedGrantStore
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfPersistedGrantStore{TContext}"/> class.
    /// </summary>
    public EfPersistedGrantStore(IDbContextFactory<TContext> contexts)
    {
        _contexts = contexts;
    }

    /// <inheritdoc />
    public async Task StoreAsync(PersistedGrant grant)
    {
        ArgumentNullException.ThrowIfNull(grant);
        try
        {
            await UpsertAsync(grant);
        }
        catch (DbUpdateException)
        {
            // Another request inserted the same key, or deleted it, in between: the second time it is seen.
            await UpsertAsync(grant);
        }
    }

    /// <inheritdoc />
    public async Task<PersistedGrant?> GetAsync(string key)
    {
        await using var context = await _contexts.CreateDbContextAsync();
        var entity = await context.Set<PersistedGrantEntity>().AsNoTracking().FirstOrDefaultAsync(g => g.Id == key);
        return entity?.ToModel();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<PersistedGrant>> GetAllAsync(PersistedGrantFilter filter)
    {
        filter.Validate();
        await using var context = await _contexts.CreateDbContextAsync();
        var entities = await Filter(context, filter).AsNoTracking().ToListAsync();
        return entities.Select(g => g.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string key)
    {
        await using var context = await _contexts.CreateDbContextAsync();
        await context.Set<PersistedGrantEntity>().Where(g => g.Id == key).ExecuteDeleteAsync();
    }

    /// <inheritdoc />
    public async Task RemoveAllAsync(PersistedGrantFilter filter)
    {
        filter.Validate();
        await using var context = await _contexts.CreateDbContextAsync();
        await Filter(context, filter).ExecuteDeleteAsync();
    }

    private async Task UpsertAsync(PersistedGrant grant)
    {
        await using var context = await _contexts.CreateDbContextAsync();
        await OidcServerDbContextExtensions.UpsertAsync(context, PersistedGrantEntity.From(grant), grant.Key);
    }

    private static IQueryable<PersistedGrantEntity> Filter(TContext context, PersistedGrantFilter filter)
    {
        IQueryable<PersistedGrantEntity> grants = context.Set<PersistedGrantEntity>();
        if (!string.IsNullOrWhiteSpace(filter.ClientId))
        {
            grants = grants.Where(g => g.ClientId == filter.ClientId);
        }

        if (!string.IsNullOrWhiteSpace(filter.SessionId))
        {
            grants = grants.Where(g => g.SessionId == filter.SessionId);
        }

        if (!string.IsNullOrWhiteSpace(filter.SubjectId))
        {
            grants = grants.Where(g => g.SubjectId == filter.SubjectId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Type))
        {
            grants = grants.Where(g => g.Type == filter.Type);
        }

        return grants;
    }
}
