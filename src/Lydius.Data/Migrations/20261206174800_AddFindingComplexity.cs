using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261206174800_AddFindingComplexity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "Snippet",
            table: "findings",
            type: "character varying(64000)",
            maxLength: 64000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(16000)",
            oldMaxLength: 16000,
            oldNullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Complexity",
            table: "findings",
            type: "jsonb",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Complexity",
            table: "findings");

        migrationBuilder.AlterColumn<string>(
            name: "Snippet",
            table: "findings",
            type: "character varying(16000)",
            maxLength: 16000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(64000)",
            oldMaxLength: 64000,
            oldNullable: true);
    }
}
