using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261213191127_AddArchitectureMetrics : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<double>(
            name: "ArchitectureAvgDistance",
            table: "analyses",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "ArchitectureAvgInstability",
            table: "analyses",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ArchitectureLowCohesionTypes",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ArchitectureMaxCoupling",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "ArchitectureMaxDistance",
            table: "analyses",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ArchitectureMaxLcom4",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ArchitectureMetricsHash",
            table: "analyses",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ArchitectureModuleCount",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ArchitectureTypeCount",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_analyses_ArchitectureMetricsHash",
            table: "analyses",
            column: "ArchitectureMetricsHash",
            filter: "\"ArchitectureMetricsHash\" IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_analyses_content_blobs_ArchitectureMetricsHash",
            table: "analyses",
            column: "ArchitectureMetricsHash",
            principalTable: "content_blobs",
            principalColumn: "Hash",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_analyses_content_blobs_ArchitectureMetricsHash",
            table: "analyses");

        migrationBuilder.DropIndex(
            name: "IX_analyses_ArchitectureMetricsHash",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureAvgDistance",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureAvgInstability",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureLowCohesionTypes",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureMaxCoupling",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureMaxDistance",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureMaxLcom4",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureMetricsHash",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureModuleCount",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ArchitectureTypeCount",
            table: "analyses");
    }
}
