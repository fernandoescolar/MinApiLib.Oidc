// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// The issuers whose JWTs are accepted as grants (RFC 7523), in the database.
/// </summary>
/// <typeparam name="TContext">The context with the tables of the server.</typeparam>
public class EfTrustedIssuerStore<TContext> : ITrustedIssuerStore
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfTrustedIssuerStore{TContext}"/> class.
    /// </summary>
    public EfTrustedIssuerStore(IDbContextFactory<TContext> contexts)
    {
        _contexts = contexts;
    }

    /// <inheritdoc />
    public async Task<TrustedIssuer?> FindByIssuerAsync(string issuer, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issuer);
        await using var context = await _contexts.CreateDbContextAsync(cancellationToken);
        var entity = await context.Set<TrustedIssuerEntity>().AsNoTracking().FirstOrDefaultAsync(i => i.Issuer == issuer, cancellationToken);
        return entity?.ToModel();
    }
}
