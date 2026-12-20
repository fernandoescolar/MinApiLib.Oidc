// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Installations;

/// <summary>The database server of some installations, each with its own database. SQLite has none: its file is in a volume.</summary>
public sealed class DatabaseServer(Database database, IContainer? container) : IAsyncDisposable
{
    public static async Task<DatabaseServer> StartAsync(Database database, INetwork network)
    {
        IContainer? container = database switch
        {
            Database.MongoDB => new MongoDbBuilder("mongo:8.0").WithNetwork(network).WithNetworkAliases("mongodb").Build(),
            Database.PostgreSql => new PostgreSqlBuilder("postgres:17-alpine").WithNetwork(network).WithNetworkAliases("postgres").Build(),
            _ => null
        };
        if (container != null)
        {
            await container.StartAsync();
        }

        return new(database, container);
    }

    /// <summary>The configuration of an installation that keeps its data here. The provider follows from the connection string.</summary>
    public Dictionary<string, string> Settings(string name) => database switch
    {
        Database.MongoDB => new()
        {
            ["ConnectionStrings__Mongo"] = $"mongodb://{MongoDbBuilder.DefaultUsername}:{MongoDbBuilder.DefaultPassword}@mongodb:27017",
            ["IdP__Database"] = name
        },
        Database.PostgreSql => new()
        {
            ["ConnectionStrings__Postgres"] = $"Host=postgres;Database={name};Username={PostgreSqlBuilder.DefaultUsername};Password={PostgreSqlBuilder.DefaultPassword}"
        },
        _ => []
    };

    public ValueTask DisposeAsync() => container?.DisposeAsync() ?? ValueTask.CompletedTask;
}
