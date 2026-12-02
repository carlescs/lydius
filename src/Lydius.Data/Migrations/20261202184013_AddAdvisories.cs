using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261202184013_AddAdvisories : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "advisories",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Summary = table.Column<string>(type: "text", nullable: true),
                Severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Aliases = table.Column<List<string>>(type: "text[]", nullable: false),
                Published = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Modified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Withdrawn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_advisories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "advisory_sync_states",
            columns: table => new
            {
                Ecosystem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastSyncedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_advisory_sync_states", x => x.Ecosystem);
            });

        migrationBuilder.CreateTable(
            name: "advisory_packages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AdvisoryId = table.Column<string>(type: "character varying(100)", nullable: false),
                Ecosystem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                AffectedJson = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_advisory_packages", x => x.Id);
                table.ForeignKey(
                    name: "FK_advisory_packages_advisories_AdvisoryId",
                    column: x => x.AdvisoryId,
                    principalTable: "advisories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_advisory_packages_AdvisoryId",
            table: "advisory_packages",
            column: "AdvisoryId");

        migrationBuilder.CreateIndex(
            name: "IX_advisory_packages_Ecosystem_Name",
            table: "advisory_packages",
            columns: new[] { "Ecosystem", "Name" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "advisory_packages");

        migrationBuilder.DropTable(
            name: "advisory_sync_states");

        migrationBuilder.DropTable(
            name: "advisories");
    }
}
