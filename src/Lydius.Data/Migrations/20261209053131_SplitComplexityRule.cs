using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <summary>
/// Splits <c>csharp/complexity</c> into <c>csharp/cyclomatic-complexity</c> and <c>csharp/cognitive-complexity</c>
/// (ADR 0046). Every project keeps the calculation it ran: its maximum moves to that rule, the other rule is disabled
/// (both when the old rule was), and stored findings take the rule id their message names.
/// </summary>
public partial class _20261209053131_SplitComplexityRule : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            WITH chosen AS (
                SELECT "Id",
                    lower(coalesce("RuleSettings" -> 'csharp/complexity' ->> 'calculation', '')) = 'cognitive' AS cognitive,
                    'csharp/complexity' = ANY("DisabledRules") AS disabled
                FROM projects
            ), ids AS (
                SELECT "Id", disabled,
                    CASE WHEN cognitive THEN 'csharp/cognitive-complexity' ELSE 'csharp/cyclomatic-complexity' END AS target,
                    CASE WHEN cognitive THEN 'csharp/cyclomatic-complexity' ELSE 'csharp/cognitive-complexity' END AS other
                FROM chosen
            )
            UPDATE projects p
            SET "RuleSettings" = CASE
                    WHEN p."RuleSettings" -> 'csharp/complexity' ? 'max'
                        THEN (p."RuleSettings" - 'csharp/complexity')
                            || jsonb_build_object(ids.target, jsonb_build_object('max', p."RuleSettings" -> 'csharp/complexity' -> 'max'))
                    ELSE p."RuleSettings" - 'csharp/complexity'
                END,
                "DisabledRules" = CASE
                    WHEN ids.disabled
                        THEN array_remove(array_remove(array_remove(p."DisabledRules", 'csharp/complexity'), ids.target), ids.other)
                            || ARRAY[ids.target, ids.other]
                    ELSE array_remove(p."DisabledRules", ids.other) || ARRAY[ids.other]
                END
            FROM ids
            WHERE p."Id" = ids."Id";

            UPDATE findings
            SET "RuleId" = CASE
                WHEN "Message" LIKE '% cognitive complexity of %' THEN 'csharp/cognitive-complexity'
                ELSE 'csharp/cyclomatic-complexity'
            END
            WHERE "RuleId" = 'csharp/complexity';
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            WITH state AS (
                SELECT "Id",
                    'csharp/cyclomatic-complexity' = ANY("DisabledRules") AS cyclomatic_off,
                    'csharp/cognitive-complexity' = ANY("DisabledRules") AS cognitive_off
                FROM projects
            )
            UPDATE projects p
            SET "RuleSettings" = (p."RuleSettings" - 'csharp/cyclomatic-complexity' - 'csharp/cognitive-complexity')
                    || CASE
                        WHEN s.cyclomatic_off AND NOT s.cognitive_off
                            THEN jsonb_build_object('csharp/complexity',
                                jsonb_build_object('calculation', 'Cognitive')
                                    || coalesce(p."RuleSettings" -> 'csharp/cognitive-complexity', '{}'::jsonb))
                        WHEN p."RuleSettings" ? 'csharp/cyclomatic-complexity'
                            THEN jsonb_build_object('csharp/complexity', p."RuleSettings" -> 'csharp/cyclomatic-complexity')
                        ELSE '{}'::jsonb
                    END,
                "DisabledRules" = array_remove(array_remove(array_remove(p."DisabledRules", 'csharp/cyclomatic-complexity'), 'csharp/cognitive-complexity'), 'csharp/complexity')
                    || CASE WHEN s.cyclomatic_off AND s.cognitive_off THEN ARRAY['csharp/complexity'] ELSE ARRAY[]::text[] END
            FROM state s
            WHERE p."Id" = s."Id";

            UPDATE findings
            SET "RuleId" = 'csharp/complexity'
            WHERE "RuleId" IN ('csharp/cyclomatic-complexity', 'csharp/cognitive-complexity');
            """);
    }
}
