// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>A SQLite file, for one instance of the identity provider, or a database in memory that is lost when it stops.</summary>
public sealed class SqliteIdPStorage : EfIdPStorage, IDisposable
{
    // A database in memory lives while a connection to it is open.
    private readonly SqliteConnection? _keepAlive;

    public SqliteIdPStorage(EfStorageOptions options)
        : base(options)
    {
        var connection = new SqliteConnectionStringBuilder(options.ConnectionString);
        if (connection.Mode == SqliteOpenMode.Memory)
        {
            _keepAlive = new SqliteConnection(options.ConnectionString);
            _keepAlive.Open();
        }
        else if (Path.GetDirectoryName(connection.DataSource) is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
        }
    }

    /// <summary>A new database in memory.</summary>
    public static SqliteIdPStorage InMemory(TimeSpan eventsRetention)
        => new(new EfStorageOptions(
            new SqliteConnectionStringBuilder { DataSource = "idp-" + Guid.NewGuid().ToString("N"), Mode = SqliteOpenMode.Memory, Cache = SqliteCacheMode.Shared }.ConnectionString,
            eventsRetention));

    public void Dispose() => _keepAlive?.Dispose();

    protected override void AddContext(IServiceCollection services)
    {
        // The host disposes what a factory of its services creates, and the database in memory with it, when it stops.
        services.AddSingleton(_ => this);
        AddContext<SqliteIdPDbContext>(services, (sp, context) =>
        {
            _ = sp.GetRequiredService<SqliteIdPStorage>();
            context.UseSqlite(Options.ConnectionString).AddInterceptors(new SqliteUnicodeInterceptor());
        });
    }
}
