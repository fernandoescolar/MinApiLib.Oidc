// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// The signing keys of automatic key management, in the database.
/// </summary>
/// <typeparam name="TContext">The context with the tables of the server.</typeparam>
public class EfSigningKeyStore<TContext> : ISigningKeyStore
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfSigningKeyStore{TContext}"/> class.
    /// </summary>
    public EfSigningKeyStore(IDbContextFactory<TContext> contexts)
    {
        _contexts = contexts;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<SerializedKey>> LoadKeysAsync()
    {
        await using var context = await _contexts.CreateDbContextAsync();
        var entities = await context.Set<SigningKeyEntity>().AsNoTracking().ToListAsync();
        return entities.Select(k => k.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task StoreKeyAsync(SerializedKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        await using var context = await _contexts.CreateDbContextAsync();
        await OidcServerDbContextExtensions.UpsertAsync(context, SigningKeyEntity.From(key), key.Id);
    }

    /// <inheritdoc />
    public async Task DeleteKeyAsync(string id)
    {
        await using var context = await _contexts.CreateDbContextAsync();
        await context.Set<SigningKeyEntity>().Where(k => k.Id == id).ExecuteDeleteAsync();
    }
}
