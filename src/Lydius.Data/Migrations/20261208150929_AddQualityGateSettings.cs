using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261208150929_AddQualityGateSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "QualityGate",
            table: "server_settings",
            type: "jsonb",
            nullable: false,
            defaultValueSql: "'{\"conditions\":[{\"scope\":\"New\",\"severity\":\"High\",\"match\":\"AtOrAbove\",\"maxIssues\":0}]}'::jsonb");

        migrationBuilder.AddColumn<string>(
            name: "QualityGate",
            table: "projects",
            type: "jsonb",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "QualityGate",
            table: "server_settings");

        migrationBuilder.DropColumn(
            name: "QualityGate",
            table: "projects");
    }
}
