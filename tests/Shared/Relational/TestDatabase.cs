// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using Microsoft.EntityFrameworkCore;

namespace MinApiLib.Oidc.Testing;

/// <summary>An empty database with the tables of the context, deleted at the end.</summary>
public sealed class TestDatabase<TContext> : IDbContextFactory<TContext>, IAsyncDisposable
    where TContext : DbContext
{
    private readonly DbContextOptions<TContext> _options;
    private readonly string? _file;

    internal TestDatabase(DbContextOptions<TContext> options, string? file)
    {
        _options = options;
        _file = file;
    }

    public TContext CreateDbContext() => (TContext)Activator.CreateInstance(typeof(TContext), _options)!;

    public async ValueTask DisposeAsync()
    {
        if (_file == null)
        {
            // The container goes away with its databases.
            return;
        }

        await using var context = CreateDbContext();
        await context.Database.EnsureDeletedAsync();
    }
}
