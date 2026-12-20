// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// The identity resources, API scopes and API resources, in the database.
/// </summary>
/// <typeparam name="TContext">The context with the tables of the server.</typeparam>
public class EfResourceStore<TContext> : IResourceStore
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfResourceStore{TContext}"/> class.
    /// </summary>
    public EfResourceStore(IDbContextFactory<TContext> contexts)
    {
        _contexts = contexts;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IdentityResource>> FindIdentityResourcesByScopeNameAsync(IEnumerable<string> scopeNames)
    {
        ArgumentNullException.ThrowIfNull(scopeNames);
        var names = scopeNames.ToList();
        await using var context = await _contexts.CreateDbContextAsync();
        var entities = await context.Set<IdentityResourceEntity>().AsNoTracking().Where(r => names.Contains(r.Name)).ToListAsync();
        return entities.Select(e => e.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ApiScope>> FindApiScopesByNameAsync(IEnumerable<string> scopeNames)
    {
        ArgumentNullException.ThrowIfNull(scopeNames);
        var names = scopeNames.ToList();
        await using var context = await _contexts.CreateDbContextAsync();
        var entities = await context.Set<ApiScopeEntity>().AsNoTracking().Where(s => names.Contains(s.Name)).ToListAsync();
        return entities.Select(e => e.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ApiResource>> FindApiResourcesByScopeNameAsync(IEnumerable<string> scopeNames)
    {
        ArgumentNullException.ThrowIfNull(scopeNames);
        var names = scopeNames.ToList();
        await using var context = await _contexts.CreateDbContextAsync();
        var entities = await context.Set<ApiResourceEntity>().AsNoTracking().Where(r => r.Scopes.Any(s => names.Contains(s))).ToListAsync();
        return entities.Select(e => e.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ApiResource>> FindApiResourcesByNameAsync(IEnumerable<string> apiResourceNames)
    {
        ArgumentNullException.ThrowIfNull(apiResourceNames);
        var names = apiResourceNames.ToList();
        await using var context = await _contexts.CreateDbContextAsync();
        var entities = await context.Set<ApiResourceEntity>().AsNoTracking().Where(r => names.Contains(r.Name)).ToListAsync();
        return entities.Select(e => e.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<Resources> GetAllResourcesAsync()
    {
        await using var context = await _contexts.CreateDbContextAsync();
        var identity = await context.Set<IdentityResourceEntity>().AsNoTracking().ToListAsync();
        var apis = await context.Set<ApiResourceEntity>().AsNoTracking().ToListAsync();
        var scopes = await context.Set<ApiScopeEntity>().AsNoTracking().ToListAsync();
        return new Resources(identity.Select(r => r.ToModel()), apis.Select(r => r.ToModel()), scopes.Select(s => s.ToModel()));
    }
}
