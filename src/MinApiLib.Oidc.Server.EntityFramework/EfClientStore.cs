// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// The clients, in the database.
/// </summary>
/// <typeparam name="TContext">The context with the tables of the server.</typeparam>
public class EfClientStore<TContext> : IClientStore
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfClientStore{TContext}"/> class.
    /// </summary>
    public EfClientStore(IDbContextFactory<TContext> contexts)
    {
        _contexts = contexts;
    }

    /// <inheritdoc />
    public async Task<Client?> FindClientByIdAsync(string clientId)
    {
        await using var context = await _contexts.CreateDbContextAsync();
        var entity = await context.Set<ClientEntity>().AsNoTracking().FirstOrDefaultAsync(c => c.ClientId == clientId);
        return entity?.ToModel();
    }
}
