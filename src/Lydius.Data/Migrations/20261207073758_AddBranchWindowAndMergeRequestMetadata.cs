using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261207073758_AddBranchWindowAndMergeRequestMetadata : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ActiveBranchWindowDays",
            table: "server_settings",
            type: "integer",
            nullable: false,
            defaultValue: 30);

        migrationBuilder.AddColumn<int>(
            name: "ActiveBranchWindowDays",
            table: "projects",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "MergeRequestTitle",
            table: "analyses",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "MergeRequestUrl",
            table: "analyses",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_analyses_MergeRequestId",
            table: "analyses",
            column: "MergeRequestId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_analyses_MergeRequestId",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "ActiveBranchWindowDays",
            table: "server_settings");

        migrationBuilder.DropColumn(
            name: "ActiveBranchWindowDays",
            table: "projects");

        migrationBuilder.DropColumn(
            name: "MergeRequestTitle",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "MergeRequestUrl",
            table: "analyses");
    }
}
