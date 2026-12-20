// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

public sealed class PostgreSqlIdPDbContext(DbContextOptions<PostgreSqlIdPDbContext> options) : IdPDbContext(options)
{
    protected override string JsonColumnType => "jsonb";

    protected override SqlExpression ReadJson(SqlExpression json, string name)
        => new SqlFunctionExpression("jsonb_extract_path_text", [json, new SqlConstantExpression(name, Text)], nullable: true, [true, false], typeof(string), Text);
}
