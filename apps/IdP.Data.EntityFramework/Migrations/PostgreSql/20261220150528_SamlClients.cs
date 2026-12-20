using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdP.Data.EntityFramework.Migrations.PostgreSql;

/// <inheritdoc />
public partial class _20261220150528_SamlClients : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SamlApplications",
            columns: table => new
            {
                ClientId = table.Column<string>(type: "text", nullable: false),
                EntityId = table.Column<string>(type: "text", nullable: false),
                ConsumerServices = table.Column<string>(type: "jsonb", nullable: false),
                LogoutUrl = table.Column<string>(type: "text", nullable: true),
                LogoutResponseUrl = table.Column<string>(type: "text", nullable: true),
                LogoutBinding = table.Column<int>(type: "integer", nullable: false),
                SigningCertificates = table.Column<List<string>>(type: "text[]", nullable: false),
                RequireSignedRequests = table.Column<bool>(type: "boolean", nullable: false),
                EncryptionCertificate = table.Column<string>(type: "text", nullable: true),
                EncryptAssertions = table.Column<bool>(type: "boolean", nullable: false),
                EncryptionAlgorithm = table.Column<int>(type: "integer", nullable: false),
                SignResponse = table.Column<bool>(type: "boolean", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Attributes = table.Column<string>(type: "jsonb", nullable: false),
                AllowIdPInitiated = table.Column<bool>(type: "boolean", nullable: false),
                DefaultRelayState = table.Column<string>(type: "text", nullable: true),
                AssertionLifetime = table.Column<int>(type: "integer", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SamlApplications", x => x.ClientId);
            });

        migrationBuilder.CreateTable(
            name: "SamlCertificates",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                Pfx = table.Column<string>(type: "text", nullable: false),
                Thumbprint = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ActivatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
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
