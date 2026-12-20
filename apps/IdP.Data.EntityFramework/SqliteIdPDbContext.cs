// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

public sealed class SqliteIdPDbContext(DbContextOptions<SqliteIdPDbContext> options) : IdPDbContext(options)
{
    protected override string JsonColumnType => "TEXT";

    protected override SqlExpression ReadJson(SqlExpression json, string name)
        => new SqlFunctionExpression("json_extract", [json, new SqlConstantExpression($"$.\"{name}\"", Text)], nullable: true, [true, false], typeof(string), Text);
}
