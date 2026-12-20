// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// Allows the CORS origins of the clients in the database.
/// </summary>
/// <typeparam name="TContext">The context with the tables of the server.</typeparam>
public class EfCorsPolicyService<TContext> : ICorsPolicyService
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfCorsPolicyService{TContext}"/> class.
    /// </summary>
    public EfCorsPolicyService(IDbContextFactory<TContext> contexts)
    {
        _contexts = contexts;
    }

    /// <inheritdoc />
    public async Task<bool> IsOriginAllowedAsync(string origin)
    {
        if (string.IsNullOrWhiteSpace(origin))
        {
            return false;
        }

        var lower = origin.ToLowerInvariant();
        await using var context = await _contexts.CreateDbContextAsync();
        return await context.Set<ClientEntity>().AnyAsync(c => c.AllowedCorsOrigins.Contains(lower));
    }
}
