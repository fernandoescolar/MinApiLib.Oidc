#:sdk Aspire.AppHost.Sdk@13.6.5
#:package Aspire.Hosting.MongoDB
#:package Aspire.Hosting.PostgreSQL
#:package Aspire.Hosting.Redis
#:project IdP/IdP.csproj

// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

// The dashboard and the orchestrator come as NuGet packages, so it runs with dotnet run, without the Aspire CLI.
#:property NoWarn=$(NoWarn);ASPIRE010

// Runs the identity provider with Aspire: its database and Redis in containers, the IdP on them, and the Aspire
// dashboard with its logs and traces. From this folder:
//
//   dotnet run apphost.cs                          MongoDB
//   dotnet run apphost.cs -- --storage PostgreSql  PostgreSQL
//   dotnet run apphost.cs -- --storage Sqlite      a SQLite file, without containers
//   dotnet run apphost.cs -- --storage InMemory    in memory, without containers: nothing survives a restart
//
// The IdP keeps the URL of its launch profile, https://localhost:5100, and the Development environment, so the
// administrator is admin / admin123 (IdP/appsettings.Development.json).

var builder = DistributedApplication.CreateBuilder(args);

var storage = builder.Configuration["storage"] ?? "MongoDB";
var idp = builder.AddProject<Projects.IdP>("idp", launchProfileName: "https")
    .WithEnvironment("IdP__Storage__Provider", storage)
    .WithHttpHealthCheck("/health");

// Users, clients, grants, signing keys and events live in this database, which survives restarts in a volume. The
// database server creates its admin user only when the volume is empty, so the password must stay the same from one run
// to the next: a password Aspire generates, and keeps in user secrets, breaks the volume as soon as it is generated
// again. A fixed password for this local database, published only on 127.0.0.1, and a named volume avoid it.
switch (storage.ToUpperInvariant())
{
    case "MONGODB":
        var mongoPassword = builder.AddParameter("mongodb-password", "minapilib-oidc-idp", secret: true);
        var mongo = builder.AddMongoDB("mongodb", password: mongoPassword)
            .WithDataVolume("minapilib-oidc-idp-mongodb")
            .AddDatabase("idp-database", databaseName: "idp");
        idp.WithReference(mongo, connectionName: "Mongo").WaitFor(mongo);
        break;

    case "POSTGRESQL":
        var postgresPassword = builder.AddParameter("postgres-password", "minapilib-oidc-idp", secret: true);
        var postgres = builder.AddPostgres("postgres", password: postgresPassword)
            .WithDataVolume("minapilib-oidc-idp-postgres")
            .AddDatabase("idp-database", databaseName: "idp");
        idp.WithReference(postgres, connectionName: "Postgres").WaitFor(postgres);
        break;

    case "SQLITE" or "INMEMORY":
        break;

    default:
        throw new InvalidOperationException($"Unknown storage '{storage}': use MongoDB, PostgreSql, Sqlite or InMemory.");
}

// The distributed cache of the IdP, and with it the replay cache of MinApiLib.Oidc.Redis: each DPoP proof and client
// assertion is accepted once even with several instances of the IdP. It holds nothing that must survive a restart, so
// it has no volume. SQLite and memory are for one instance, which does not need it.
if (storage.ToUpperInvariant() is "MONGODB" or "POSTGRESQL")
{
    var redis = builder.AddRedis("redis");
    idp.WithReference(redis, connectionName: "Redis").WaitFor(redis);
}

builder.Build().Run();
