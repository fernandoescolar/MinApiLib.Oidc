using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdP.Data.EntityFramework.Migrations.Sqlite;

/// <inheritdoc />
public partial class _20261220150527_SamlClients : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SamlApplications",
            columns: table => new
            {
                ClientId = table.Column<string>(type: "TEXT", nullable: false),
                EntityId = table.Column<string>(type: "TEXT", nullable: false),
                ConsumerServices = table.Column<string>(type: "TEXT", nullable: false),
                LogoutUrl = table.Column<string>(type: "TEXT", nullable: true),
                LogoutResponseUrl = table.Column<string>(type: "TEXT", nullable: true),
                LogoutBinding = table.Column<int>(type: "INTEGER", nullable: false),
                SigningCertificates = table.Column<string>(type: "TEXT", nullable: false),
                RequireSignedRequests = table.Column<bool>(type: "INTEGER", nullable: false),
                EncryptionCertificate = table.Column<string>(type: "TEXT", nullable: true),
                EncryptAssertions = table.Column<bool>(type: "INTEGER", nullable: false),
                EncryptionAlgorithm = table.Column<int>(type: "INTEGER", nullable: false),
                SignResponse = table.Column<bool>(type: "INTEGER", nullable: false),
                UserId = table.Column<int>(type: "INTEGER", nullable: false),
                Attributes = table.Column<string>(type: "TEXT", nullable: false),
                AllowIdPInitiated = table.Column<bool>(type: "INTEGER", nullable: false),
                DefaultRelayState = table.Column<string>(type: "TEXT", nullable: true),
                AssertionLifetime = table.Column<int>(type: "INTEGER", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SamlApplications", x => x.ClientId);
            });

        migrationBuilder.CreateTable(
            name: "SamlCertificates",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                Pfx = table.Column<string>(type: "TEXT", nullable: false),
                Thumbprint = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                ActivatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SamlCertificates", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SamlApplications_EntityId",
            table: "SamlApplications",
            column: "EntityId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SamlApplications");

        migrationBuilder.DropTable(
            name: "SamlCertificates");
    }
}
