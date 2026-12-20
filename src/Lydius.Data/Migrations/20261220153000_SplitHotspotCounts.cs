using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
[DbContext(typeof(LydiusDbContext))]
[Migration("20261220153000_SplitHotspotCounts")]
public partial class _20261220153000_SplitHotspotCounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsSecurityHotspot",
            table: "findings",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "HotspotExistingIssues",
            table: "analyses",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "HotspotNewIssues",
            table: "analyses",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        // Classify findings already stored for rules designated as security hotspots and fill analysis hotspot counts.
        migrationBuilder.Sql(
            """
            UPDATE findings SET "IsSecurityHotspot" = TRUE
            WHERE "RuleId" IN (
                'csharp/cleartext-protocol',
                'csharp/csrf-disabled',
                'csharp/custom-crypto',
                'csharp/input-validation-disabled',
                'csharp/insecure-cookie',
                'csharp/insecure-random',
                'csharp/insecure-temp-file',
                'csharp/missing-authorization',
                'csharp/permissive-cors',
                'csharp/regex-dos',
                'csharp/request-size-limit-disabled',
                'csharp/sensitive-data-exposure',
                'csharp/unrestricted-file-upload',
                'csharp/unsafe-code',
                'csharp/weak-hash',
                'csharp/world-accessible-file',
                'typescript/insecure-cookie',
                'typescript/insecure-random',
                'typescript/regex-dos',
                'typescript/weak-hash',
                'java/insecure-random',
                'java/weak-hash',
                'html/cleartext-url',
                'css/cleartext-url',
                'html/ineffective-sandbox',
                'html/javascript-url',
                'html/missing-integrity',
                'html/missing-noopener'
            );

            WITH hotspot_fingerprints AS (
                SELECT f."AnalysisId" AS analysis_id, BOOL_OR(f."IsNew") AS is_new
                FROM findings f
                JOIN analyses a ON a."Id" = f."AnalysisId"
                WHERE f."IsSecurityHotspot"
                  AND NOT EXISTS (
                      SELECT 1 FROM issues i
                      WHERE i."BranchId" = a."BranchId" AND i."Fingerprint" = f."Fingerprint" AND i."Status" IN (2, 3))
                GROUP BY f."AnalysisId", f."Fingerprint"
            ),
            hotspot_counts AS (
                SELECT analysis_id,
                    COUNT(*) FILTER (WHERE is_new) AS new_count,
                    COUNT(*) FILTER (WHERE NOT is_new) AS existing_count
                FROM hotspot_fingerprints
                GROUP BY analysis_id
            )
            UPDATE analyses a SET
                "HotspotNewIssues" = c.new_count,
                "HotspotExistingIssues" = c.existing_count
            FROM hotspot_counts c
            WHERE a."Id" = c.analysis_id;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "IsSecurityHotspot", table: "findings");
        migrationBuilder.DropColumn(name: "HotspotExistingIssues", table: "analyses");
        migrationBuilder.DropColumn(name: "HotspotNewIssues", table: "analyses");
    }
}
