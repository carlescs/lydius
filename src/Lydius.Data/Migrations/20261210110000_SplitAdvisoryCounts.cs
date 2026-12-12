using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
[DbContext(typeof(LydiusDbContext))]
[Migration("20261210110000_SplitAdvisoryCounts")]
public partial class _20261210110000_SplitAdvisoryCounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AdvisoryExistingIssues",
            table: "analyses",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "AdvisoryNewIssues",
            table: "analyses",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        // Count the advisories (kind 1 = SCA) of analyses stored before the split: distinct fingerprints that are not
        // dismissed (status 2 = false positive, 3 = won't fix), new when any of their findings is new.
        migrationBuilder.Sql(
            """
            UPDATE analyses a SET
                "AdvisoryNewIssues" = c.new_count,
                "AdvisoryExistingIssues" = c.existing_count
            FROM (
                SELECT a2."Id" AS id,
                    COUNT(*) FILTER (WHERE g.is_new) AS new_count,
                    COUNT(*) FILTER (WHERE NOT g.is_new) AS existing_count
                FROM analyses a2
                JOIN LATERAL (
                    SELECT f."Fingerprint", BOOL_OR(f."IsNew") AS is_new
                    FROM findings f
                    WHERE f."AnalysisId" = a2."Id" AND f."Kind" = 1
                      AND NOT EXISTS (
                          SELECT 1 FROM issues i
                          WHERE i."BranchId" = a2."BranchId" AND i."Fingerprint" = f."Fingerprint" AND i."Status" IN (2, 3))
                    GROUP BY f."Fingerprint"
                ) g ON TRUE
                GROUP BY a2."Id"
            ) c
            WHERE a."Id" = c.id;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "AdvisoryExistingIssues", table: "analyses");
        migrationBuilder.DropColumn(name: "AdvisoryNewIssues", table: "analyses");
    }
}
