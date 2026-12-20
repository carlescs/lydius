using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261220172840_SplitCodeSmellCounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsCodeSmell",
            table: "findings",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "CodeSmellExistingIssues",
            table: "analyses",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "CodeSmellNewIssues",
            table: "analyses",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        // Classify findings already stored for rules designated as code smells and fill analysis code-smell counts.
        migrationBuilder.Sql(
            """
            UPDATE findings SET "IsCodeSmell" = TRUE
            WHERE "RuleId" IN (
                'csharp/cognitive-complexity',
                'csharp/cyclomatic-complexity',
                'csharp/empty-catch',
                'csharp/high-coupling',
                'csharp/low-cohesion',
                'csharp/nested-ternary',
                'csharp/prefer-async',
                'csharp/sync-over-async',
                'csharp/todo-comment'
            );

            WITH smell_fingerprints AS (
                SELECT f."AnalysisId" AS analysis_id, BOOL_OR(f."IsNew") AS is_new
                FROM findings f
                JOIN analyses a ON a."Id" = f."AnalysisId"
                WHERE f."IsCodeSmell" AND NOT f."IsSecurityHotspot"
                  AND NOT EXISTS (
                      SELECT 1 FROM issues i
                      WHERE i."BranchId" = a."BranchId" AND i."Fingerprint" = f."Fingerprint" AND i."Status" IN (2, 3))
                GROUP BY f."AnalysisId", f."Fingerprint"
            ),
            smell_counts AS (
                SELECT analysis_id,
                    COUNT(*) FILTER (WHERE is_new) AS new_count,
                    COUNT(*) FILTER (WHERE NOT is_new) AS existing_count
                FROM smell_fingerprints
                GROUP BY analysis_id
            )
            UPDATE analyses a SET
                "CodeSmellNewIssues" = c.new_count,
                "CodeSmellExistingIssues" = c.existing_count
            FROM smell_counts c
            WHERE a."Id" = c.analysis_id;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsCodeSmell",
            table: "findings");

        migrationBuilder.DropColumn(
            name: "CodeSmellExistingIssues",
            table: "analyses");

        migrationBuilder.DropColumn(
            name: "CodeSmellNewIssues",
            table: "analyses");
    }
}
