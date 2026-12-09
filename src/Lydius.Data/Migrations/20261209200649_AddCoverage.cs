using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261209200649_AddCoverage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CoverableBranches",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "CoverableLines",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CoverageHash",
            table: "analyses",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "CoveredBranches",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "CoveredLines",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "NewCoverableBranches",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "NewCoverableLines",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "NewCoveredBranches",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "NewCoveredLines",
            table: "analyses",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_analyses_CoverageHash",
            table: "analyses",
            column: "CoverageHash",
            filter: "\"CoverageHash\" IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_analyses_content_blobs_CoverageHash",
            table: "analyses",
            column: "CoverageHash",
            principalTable: "content_blobs",
            principalColumn: "Hash",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_analyses_content_blobs_CoverageHash",
            table: "analyses");

        migrationBuilder.DropIndex(
            name: "IX_analyses_CoverageHash",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "CoverableBranches",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "CoverableLines",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "CoverageHash",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "CoveredBranches",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "CoveredLines",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "NewCoverableBranches",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "NewCoverableLines",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "NewCoveredBranches",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "NewCoveredLines",
            table: "analyses");
    }
}
