// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>For <c>dotnet ef migrations add</c>; it does not connect.</summary>
internal sealed class PostgreSqlDesignTimeFactory : IDesignTimeDbContextFactory<PostgreSqlIdPDbContext>
{
    public PostgreSqlIdPDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PostgreSqlIdPDbContext>().UseNpgsql("Host=localhost").Options);
}
