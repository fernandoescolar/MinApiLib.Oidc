using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdP.Data.EntityFramework.Migrations.PostgreSql;

/// <inheritdoc />
public partial class _20261220142714_RetiredSigningKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "Retired",
            table: "SigningKeys",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Retired",
            table: "SigningKeys");
    }
}
