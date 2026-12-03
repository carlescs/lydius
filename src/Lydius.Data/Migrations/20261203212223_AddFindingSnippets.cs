using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261203212223_AddFindingSnippets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "EndLine",
            table: "findings",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Snippet",
            table: "findings",
            type: "character varying(16000)",
            maxLength: 16000,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "SnippetStartLine",
            table: "findings",
            type: "integer",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EndLine",
            table: "findings");

        migrationBuilder.DropColumn(
            name: "Snippet",
            table: "findings");

        migrationBuilder.DropColumn(
            name: "SnippetStartLine",
            table: "findings");
    }
}
