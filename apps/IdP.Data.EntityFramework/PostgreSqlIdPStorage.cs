// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

public sealed class PostgreSqlIdPStorage(EfStorageOptions options) : EfIdPStorage(options)
{
    protected override void AddContext(IServiceCollection services)
        => AddContext<PostgreSqlIdPDbContext>(services, (_, context) => context.UseNpgsql(Options.ConnectionString));
}
