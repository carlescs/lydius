using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261206091914_AddProjectMaxCyclomaticComplexity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "MaxCyclomaticComplexity",
            table: "projects",
            type: "integer",
            nullable: false,
            defaultValue: 15);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "MaxCyclomaticComplexity",
            table: "projects");
    }
}
