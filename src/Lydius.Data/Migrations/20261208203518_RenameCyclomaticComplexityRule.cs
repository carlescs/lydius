using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <summary>
/// Renames <c>csharp/cyclomatic-complexity</c> to <c>csharp/complexity</c> across disabled rules, rule settings,
/// and stored findings so existing projects keep their configuration and finding history.
/// </summary>
public partial class _20261208203518_RenameCyclomaticComplexityRule : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            UPDATE projects
            SET "DisabledRules" = CASE
                WHEN 'csharp/complexity' = ANY("DisabledRules")
                    THEN array_remove("DisabledRules", 'csharp/cyclomatic-complexity')
                ELSE array_replace("DisabledRules", 'csharp/cyclomatic-complexity', 'csharp/complexity')
            END
            WHERE 'csharp/cyclomatic-complexity' = ANY("DisabledRules");

            UPDATE projects
            SET "RuleSettings" = CASE
                WHEN "RuleSettings" ? 'csharp/complexity'
                    THEN "RuleSettings" - 'csharp/cyclomatic-complexity'
                ELSE ("RuleSettings" - 'csharp/cyclomatic-complexity')
                    || jsonb_build_object('csharp/complexity', "RuleSettings" -> 'csharp/cyclomatic-complexity')
            END
            WHERE "RuleSettings" ? 'csharp/cyclomatic-complexity';

            UPDATE findings
            SET "RuleId" = 'csharp/complexity'
            WHERE "RuleId" = 'csharp/cyclomatic-complexity';
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            UPDATE projects
            SET "DisabledRules" = CASE
                WHEN 'csharp/cyclomatic-complexity' = ANY("DisabledRules")
                    THEN array_remove("DisabledRules", 'csharp/complexity')
                ELSE array_replace("DisabledRules", 'csharp/complexity', 'csharp/cyclomatic-complexity')
            END
            WHERE 'csharp/complexity' = ANY("DisabledRules");

            UPDATE projects
            SET "RuleSettings" = CASE
                WHEN "RuleSettings" ? 'csharp/cyclomatic-complexity'
                    THEN "RuleSettings" - 'csharp/complexity'
                ELSE ("RuleSettings" - 'csharp/complexity')
                    || jsonb_build_object('csharp/cyclomatic-complexity', "RuleSettings" -> 'csharp/complexity')
            END
            WHERE "RuleSettings" ? 'csharp/complexity';

            UPDATE findings
            SET "RuleId" = 'csharp/cyclomatic-complexity'
            WHERE "RuleId" = 'csharp/complexity';
            """);
    }
}
