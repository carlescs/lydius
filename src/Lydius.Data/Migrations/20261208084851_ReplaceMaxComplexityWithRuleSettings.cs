using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <summary>
/// Rule parameters come from plugins now (ADR 0040): the cyclomatic complexity maximum moves from its own column into
/// the generic <c>RuleSettings</c> (rule id → parameter → value). Projects on the default (15) store nothing.
/// </summary>
public partial class _20261208084851_ReplaceMaxComplexityWithRuleSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "RuleSettings",
            table: "projects",
            type: "jsonb",
            nullable: false,
            defaultValueSql: "'{}'::jsonb");

        migrationBuilder.Sql(
            """
            UPDATE projects
            SET "RuleSettings" = jsonb_build_object('csharp/cyclomatic-complexity', jsonb_build_object('max', "MaxCyclomaticComplexity"))
            WHERE "MaxCyclomaticComplexity" <> 15;
            """);

        migrationBuilder.DropColumn(
            name: "MaxCyclomaticComplexity",
            table: "projects");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "MaxCyclomaticComplexity",
            table: "projects",
            type: "integer",
            nullable: false,
            defaultValue: 15);

        migrationBuilder.Sql(
            """
            UPDATE projects
            SET "MaxCyclomaticComplexity" = ("RuleSettings" -> 'csharp/cyclomatic-complexity' ->> 'max')::integer
            WHERE jsonb_typeof("RuleSettings" -> 'csharp/cyclomatic-complexity' -> 'max') = 'number';
            """);

        migrationBuilder.DropColumn(
            name: "RuleSettings",
            table: "projects");
    }
}
