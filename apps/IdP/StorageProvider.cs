// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP;

/// <summary>The database the identity provider runs on.</summary>
public enum StorageProvider
{
    /// <summary>MongoDB, in <c>ConnectionStrings:Mongo</c>.</summary>
    MongoDB,

    /// <summary>A SQLite file, in <c>ConnectionStrings:Sqlite</c>: no database server, and one instance.</summary>
    Sqlite,

    /// <summary>PostgreSQL, in <c>ConnectionStrings:Postgres</c>.</summary>
    PostgreSql,

    /// <summary>In memory, for demos and tests: everything is lost when the server stops.</summary>
    InMemory
}
