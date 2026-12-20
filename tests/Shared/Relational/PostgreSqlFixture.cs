// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

[assembly: AssemblyFixture(typeof(MinApiLib.Oidc.Testing.PostgreSqlFixture))]

namespace MinApiLib.Oidc.Testing;

/// <summary>A PostgreSQL server in Docker, shared by the tests of an assembly; each test uses a database of its own.</summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    private string ConnectionString(string database)
        => new Npgsql.NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = database, Pooling = false }.ConnectionString;

    /// <summary>An empty database of that provider, with the tables of the context.</summary>
    public async Task<TestDatabase<TContext>> CreateAsync<TContext>(DatabaseProvider provider)
        where TContext : DbContext
    {
        var name = "test_" + Guid.NewGuid().ToString("N");
        var builder = new DbContextOptionsBuilder<TContext>();
        string? file = null;
        if (provider == DatabaseProvider.Sqlite)
        {
            file = Path.Combine(Path.GetTempPath(), name + ".db");
            builder.UseSqlite(new SqliteConnectionStringBuilder { DataSource = file, Pooling = false }.ConnectionString);
        }
        else
        {
            builder.UseNpgsql(ConnectionString(name));
        }

        var database = new TestDatabase<TContext>(builder.Options, file);
        await using var context = database.CreateDbContext();
        await context.Database.EnsureCreatedAsync(Xunit.TestContext.Current.CancellationToken);
        return database;
    }

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
