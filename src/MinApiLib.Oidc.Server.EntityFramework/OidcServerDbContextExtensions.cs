// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// Writes the configuration of the server: use it to seed the database or from an administration tool.
/// </summary>
public static class OidcServerDbContextExtensions
{
    /// <summary>
    /// Inserts or replaces a client and saves the changes of the context. Answers whether it was inserted.
    /// </summary>
    public static Task<bool> UpsertAsync(this DbContext context, Client model, CancellationToken cancellationToken = default)
        => UpsertAsync(context, ClientEntity.From(model), model.ClientId, cancellationToken);

    /// <summary>
    /// Inserts or replaces an identity resource and saves the changes of the context. Answers whether it was inserted.
    /// </summary>
    public static Task<bool> UpsertAsync(this DbContext context, IdentityResource model, CancellationToken cancellationToken = default)
        => UpsertAsync(context, IdentityResourceEntity.From(model), model.Name, cancellationToken);

    /// <summary>
    /// Inserts or replaces an API scope and saves the changes of the context. Answers whether it was inserted.
    /// </summary>
    public static Task<bool> UpsertAsync(this DbContext context, ApiScope model, CancellationToken cancellationToken = default)
        => UpsertAsync(context, ApiScopeEntity.From(model), model.Name, cancellationToken);

    /// <summary>
    /// Inserts or replaces an API resource and saves the changes of the context. Answers whether it was inserted.
    /// </summary>
    public static Task<bool> UpsertAsync(this DbContext context, ApiResource model, CancellationToken cancellationToken = default)
        => UpsertAsync(context, ApiResourceEntity.From(model), model.Name, cancellationToken);

    /// <summary>
    /// Inserts or replaces a trusted issuer and saves the changes of the context. Answers whether it was inserted.
    /// </summary>
    public static Task<bool> UpsertAsync(this DbContext context, TrustedIssuer model, CancellationToken cancellationToken = default)
        => UpsertAsync(context, TrustedIssuerEntity.From(model), model.Issuer, cancellationToken);

    internal static async Task<bool> UpsertAsync<TEntity>(DbContext context, TEntity entity, string key, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(context);
        var existing = await context.Set<TEntity>().FindAsync([key], cancellationToken);
        if (existing == null)
        {
            context.Add(entity);
        }
        else
        {
            context.Entry(existing).CurrentValues.SetValues(entity);
        }

        await context.SaveChangesAsync(cancellationToken);
        return existing == null;
    }
}
