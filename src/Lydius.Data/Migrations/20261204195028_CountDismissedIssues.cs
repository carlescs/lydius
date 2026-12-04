using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261204195028_CountDismissedIssues : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "DismissedIssues",
            table: "analyses",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        // A dismissal now covers its fingerprint on every branch of the project (ADR 0033): every issue of a dismissed
        // fingerprint takes its latest dismissal.
        migrationBuilder.Sql(
            """
            UPDATE issues i
            SET "Status" = d."Status", "DismissedAt" = d."DismissedAt", "DismissedBy" = d."DismissedBy", "DismissalComment" = d."DismissalComment"
            FROM (
                SELECT DISTINCT ON ("ProjectId", "Fingerprint") "ProjectId", "Fingerprint", "Status", "DismissedAt", "DismissedBy", "DismissalComment"
                FROM issues
                WHERE "Status" IN ('FalsePositive', 'WontFix')
                ORDER BY "ProjectId", "Fingerprint", "DismissedAt" DESC NULLS LAST, "Id" DESC
            ) d
            WHERE i."ProjectId" = d."ProjectId" AND i."Fingerprint" = d."Fingerprint";
            """);

        // Dismissed issues no longer count as new or existing, nor for the gate: count again every analysis that
        // reports one, as IssueCounts does (ADR 0033).
        migrationBuilder.Sql(
            """
            WITH issue AS (
                SELECT f."AnalysisId",
                       bool_or(f."IsNew") AS is_new,
                       bool_or(f."Severity" IN ('High', 'Critical')) AS failing,
                       coalesce(bool_or(i."Status" IN ('FalsePositive', 'WontFix')), false) AS dismissed
                FROM findings f
                JOIN analyses a ON a."Id" = f."AnalysisId"
                LEFT JOIN issues i ON i."BranchId" = a."BranchId" AND i."Fingerprint" = f."Fingerprint"
                GROUP BY f."AnalysisId", f."Fingerprint"
            ), counts AS (
                SELECT "AnalysisId",
                       count(*) FILTER (WHERE dismissed) AS dismissed,
                       count(*) FILTER (WHERE is_new AND NOT dismissed) AS added,
                       count(*) FILTER (WHERE NOT is_new AND NOT dismissed) AS existing,
                       count(*) FILTER (WHERE is_new AND failing AND NOT dismissed) AS failing
                FROM issue
                GROUP BY "AnalysisId"
                HAVING bool_or(dismissed)
            )
            UPDATE analyses a
            SET "DismissedIssues" = c.dismissed,
                "NewIssues" = c.added,
                "ExistingIssues" = c.existing,
                "GateStatus" = CASE WHEN a."BaselineAnalysisId" IS NULL THEN a."GateStatus" WHEN c.failing > 0 THEN 'Failed' ELSE 'Passed' END,
                "GateReason" = CASE
                    WHEN a."BaselineAnalysisId" IS NULL THEN a."GateReason"
                    WHEN c.failing > 0 THEN c.failing || ' new critical or high issue(s).'
                    ELSE 'No new critical or high issues.' END
            FROM counts c
            WHERE a."Id" = c."AnalysisId";
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DismissedIssues",
            table: "analyses");
    }
}
