using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261207190656_OptimizeAdvisoryStorageAndDropUnusedIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_issues_ProjectId_Status",
            table: "issues");

        migrationBuilder.Sql(
            """
            DELETE FROM advisory_packages p
            USING advisories a
            WHERE p."AdvisoryId" = a."Id" AND a."Withdrawn" IS NOT NULL;
            """);

        migrationBuilder.Sql(
            """
            UPDATE advisory_packages
            SET "AffectedJson" = jsonb_strip_nulls(jsonb_build_object(
                'ranges', (
                    SELECT jsonb_agg(r)
                    FROM jsonb_array_elements(
                        CASE WHEN jsonb_typeof("AffectedJson"->'ranges') = 'array' THEN "AffectedJson"->'ranges' ELSE '[]'::jsonb END
                    ) AS r
                    WHERE r->>'type' IN ('SEMVER', 'ECOSYSTEM')
                      AND jsonb_typeof(r->'events') = 'array'
                      AND jsonb_array_length(r->'events') > 0
                ),
                'versions', CASE
                    WHEN jsonb_typeof("AffectedJson"->'versions') = 'array' AND jsonb_array_length("AffectedJson"->'versions') > 0
                        THEN "AffectedJson"->'versions'
                    ELSE NULL
                END
            ))
            WHERE "AffectedJson" ? 'package'
               OR ("AffectedJson" ? 'ranges' AND (
                    jsonb_typeof("AffectedJson"->'ranges') <> 'array'
                    OR jsonb_array_length("AffectedJson"->'ranges') = 0
                    OR EXISTS (
                        SELECT 1
                        FROM jsonb_array_elements("AffectedJson"->'ranges') AS r
                        WHERE coalesce(r->>'type', '') NOT IN ('SEMVER', 'ECOSYSTEM')
                           OR jsonb_typeof(r->'events') <> 'array'
                           OR jsonb_array_length(r->'events') = 0
                    )
               ))
               OR ("AffectedJson" ? 'versions' AND (
                    jsonb_typeof("AffectedJson"->'versions') <> 'array'
                    OR jsonb_array_length("AffectedJson"->'versions') = 0
               ));
            """);

        migrationBuilder.Sql(
            """
            ALTER TABLE findings ALTER COLUMN "Snippet" SET COMPRESSION lz4;
            ALTER TABLE findings ALTER COLUMN "DependencyPaths" SET COMPRESSION lz4;
            ALTER TABLE findings ALTER COLUMN "Complexity" SET COMPRESSION lz4;
            ALTER TABLE findings ALTER COLUMN "Message" SET COMPRESSION lz4;
            ALTER TABLE advisory_packages ALTER COLUMN "AffectedJson" SET COMPRESSION lz4;
            ALTER TABLE advisories ALTER COLUMN "Summary" SET COMPRESSION lz4;
            ALTER TABLE user_passkeys ALTER COLUMN "AttestationObject" SET COMPRESSION lz4;
            ALTER TABLE user_passkeys ALTER COLUMN "ClientDataJson" SET COMPRESSION lz4;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            ALTER TABLE findings ALTER COLUMN "Snippet" SET COMPRESSION default;
            ALTER TABLE findings ALTER COLUMN "DependencyPaths" SET COMPRESSION default;
            ALTER TABLE findings ALTER COLUMN "Complexity" SET COMPRESSION default;
            ALTER TABLE findings ALTER COLUMN "Message" SET COMPRESSION default;
            ALTER TABLE advisory_packages ALTER COLUMN "AffectedJson" SET COMPRESSION default;
            ALTER TABLE advisories ALTER COLUMN "Summary" SET COMPRESSION default;
            ALTER TABLE user_passkeys ALTER COLUMN "AttestationObject" SET COMPRESSION default;
            ALTER TABLE user_passkeys ALTER COLUMN "ClientDataJson" SET COMPRESSION default;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_issues_ProjectId_Status",
            table: "issues",
            columns: new[] { "ProjectId", "Status" });
    }
}
