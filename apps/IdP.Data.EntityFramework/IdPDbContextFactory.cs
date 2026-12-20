// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>The context of the provider, as the base the stores and repositories use.</summary>
internal sealed class IdPDbContextFactory<TContext>(IDbContextFactory<TContext> contexts) : IDbContextFactory<IdPDbContext>
    where TContext : IdPDbContext
{
    public IdPDbContext CreateDbContext() => contexts.CreateDbContext();
}
