using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261215054214_AddProjectEnabledRules : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<List<string>>(
            name: "EnabledRules",
            table: "projects",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'::text[]");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EnabledRules",
            table: "projects");
    }
}
