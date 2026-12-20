// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Startup;

/// <summary>Chooses the database from the configuration. It is the only place that knows the implementations.</summary>
public static class StorageFactory
{
    public const string DefaultSqlite = "Data Source=data/idp.db";

    public static IdPStorage Create(IConfiguration configuration, IdPOptions settings, string contentRoot)
    {
        var retention = TimeSpan.FromDays(Math.Max(settings.Events.RetentionDays, 1));
        return Provider(configuration, settings) switch
        {
            StorageProvider.MongoDB => new MongoIdPStorage(new MongoStorageOptions(Required(configuration, "Mongo"), settings.Database, retention)),
            StorageProvider.PostgreSql => new PostgreSqlIdPStorage(new EfStorageOptions(Required(configuration, "Postgres"), retention)),
            StorageProvider.InMemory => SqliteIdPStorage.InMemory(retention),
            _ => new SqliteIdPStorage(new EfStorageOptions(SqliteConnection(configuration, contentRoot), retention))
        };
    }

    /// <summary>
    /// The provider in <c>IdP:Storage:Provider</c>. Without it, the one that has a connection string, and SQLite when
    /// none has.
    /// </summary>
    public static StorageProvider Provider(IConfiguration configuration, IdPOptions settings)
    {
        if (settings.Storage.Provider is { } provider)
        {
            return provider;
        }

        if (!string.IsNullOrWhiteSpace(configuration.GetConnectionString("Mongo")))
        {
            return StorageProvider.MongoDB;
        }

        return string.IsNullOrWhiteSpace(configuration.GetConnectionString("Postgres")) ? StorageProvider.Sqlite : StorageProvider.PostgreSql;
    }

    private static string Required(IConfiguration configuration, string name)
        => configuration.GetConnectionString(name) is { } value && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"Set the connection string of the database in ConnectionStrings:{name} (ConnectionStrings__{name}).");

    // A relative path is relative to the application, not to the folder it was started from.
    private static string SqliteConnection(IConfiguration configuration, string contentRoot)
    {
        var configured = configuration.GetConnectionString("Sqlite");
        var connection = new SqliteConnectionStringBuilder(string.IsNullOrWhiteSpace(configured) ? DefaultSqlite : configured);
        if (connection.Mode != SqliteOpenMode.Memory && connection.DataSource != ":memory:")
        {
            connection.DataSource = Path.GetFullPath(connection.DataSource, contentRoot);
        }

        return connection.ConnectionString;
    }
}
