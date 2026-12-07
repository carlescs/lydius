using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261207191723_SlimSchemaAndDeduplicateBlobs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "content_blobs",
            columns: table => new
            {
                Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Content = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_content_blobs", x => x.Hash);
            });

        migrationBuilder.CreateTable(
            name: "dependency_snapshots",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                DependenciesJson = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_dependency_snapshots", x => x.Id);
            });

        migrationBuilder.Sql(
            """
            ALTER TABLE content_blobs ALTER COLUMN "Content" SET COMPRESSION lz4;
            ALTER TABLE dependency_snapshots ALTER COLUMN "DependenciesJson" SET COMPRESSION lz4;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_dependency_snapshots_Hash",
            table: "dependency_snapshots",
            column: "Hash",
            unique: true);

        migrationBuilder.AddColumn<long>(
            name: "DependencySnapshotId",
            table: "analyses",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ComplexityHash",
            table: "findings",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DependencyPathsHash",
            table: "findings",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SnippetHash",
            table: "findings",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.Sql(
            """
            WITH normalized AS (
                SELECT
                    d."AnalysisId",
                    d."Ecosystem",
                    d."Name",
                    d."Version",
                    d."IsDirect",
                    d."ManifestPath",
                    jsonb_strip_nulls(jsonb_build_object(
                        'ecosystem', CASE d."Ecosystem" WHEN 'Npm' THEN 'npm' ELSE d."Ecosystem" END,
                        'name', d."Name",
                        'version', d."Version",
                        'isDirect', d."IsDirect",
                        'manifestPath', d."ManifestPath",
                        'dependsOn', CASE
                            WHEN cardinality(d."DependsOn") > 0 THEN (
                                SELECT jsonb_agg(dep ORDER BY dep)
                                FROM (SELECT DISTINCT dep FROM unnest(d."DependsOn") AS dep) s
                            )
                            ELSE NULL
                        END
                    )) AS item
                FROM dependencies d
            ),
            by_analysis AS (
                SELECT
                    n."AnalysisId",
                    jsonb_agg(n.item ORDER BY n."ManifestPath", lower(n."Name"), n."Name", n."Version", CASE n."Ecosystem" WHEN 'NuGet' THEN 0 ELSE 1 END, n."IsDirect") AS deps_json
                FROM normalized n
                GROUP BY n."AnalysisId"
            )
            INSERT INTO dependency_snapshots ("Hash", "DependenciesJson")
            SELECT DISTINCT encode(sha256(convert_to(b.deps_json::text, 'UTF8')), 'hex'), b.deps_json
            FROM by_analysis b
            ON CONFLICT ("Hash") DO NOTHING;
            """);

        migrationBuilder.Sql(
            """
            WITH normalized AS (
                SELECT
                    d."AnalysisId",
                    d."Ecosystem",
                    d."Name",
                    d."Version",
                    d."IsDirect",
                    d."ManifestPath",
                    jsonb_strip_nulls(jsonb_build_object(
                        'ecosystem', CASE d."Ecosystem" WHEN 'Npm' THEN 'npm' ELSE d."Ecosystem" END,
                        'name', d."Name",
                        'version', d."Version",
                        'isDirect', d."IsDirect",
                        'manifestPath', d."ManifestPath",
                        'dependsOn', CASE
                            WHEN cardinality(d."DependsOn") > 0 THEN (
                                SELECT jsonb_agg(dep ORDER BY dep)
                                FROM (SELECT DISTINCT dep FROM unnest(d."DependsOn") AS dep) s
                            )
                            ELSE NULL
                        END
                    )) AS item
                FROM dependencies d
            ),
            by_analysis AS (
                SELECT
                    n."AnalysisId",
                    encode(sha256(convert_to(
                        jsonb_agg(n.item ORDER BY n."ManifestPath", lower(n."Name"), n."Name", n."Version", CASE n."Ecosystem" WHEN 'NuGet' THEN 0 ELSE 1 END, n."IsDirect")::text,
                        'UTF8'
                    )), 'hex') AS hash
                FROM normalized n
                GROUP BY n."AnalysisId"
            )
            UPDATE analyses a
            SET "DependencySnapshotId" = s."Id"
            FROM by_analysis b
            JOIN dependency_snapshots s ON s."Hash" = b.hash
            WHERE a."Id" = b."AnalysisId";
            """);

        migrationBuilder.Sql(
            """
            INSERT INTO content_blobs ("Hash", "Content")
            SELECT DISTINCT encode(sha256(convert_to(v.content, 'UTF8')), 'hex'), v.content
            FROM findings f
            CROSS JOIN LATERAL (VALUES (f."Snippet"), (f."DependencyPaths"::text), (f."Complexity"::text)) AS v(content)
            WHERE v.content IS NOT NULL
            ON CONFLICT ("Hash") DO NOTHING;
            """);

        migrationBuilder.Sql(
            """
            UPDATE findings
            SET "SnippetHash" = CASE WHEN "Snippet" IS NOT NULL THEN encode(sha256(convert_to("Snippet", 'UTF8')), 'hex') ELSE NULL END,
                "DependencyPathsHash" = CASE WHEN "DependencyPaths" IS NOT NULL THEN encode(sha256(convert_to("DependencyPaths"::text, 'UTF8')), 'hex') ELSE NULL END,
                "ComplexityHash" = CASE WHEN "Complexity" IS NOT NULL THEN encode(sha256(convert_to("Complexity"::text, 'UTF8')), 'hex') ELSE NULL END
            WHERE "Snippet" IS NOT NULL OR "DependencyPaths" IS NOT NULL OR "Complexity" IS NOT NULL;
            """);

        migrationBuilder.Sql(
            """
            UPDATE findings
            SET "HelpUri" = NULL
            WHERE "Kind" = 'Sca' AND "HelpUri" = 'https://osv.dev/vulnerability/' || "RuleId";
            """);

        migrationBuilder.DropTable(
            name: "dependencies");

        migrationBuilder.DropColumn(
            name: "FilePath",
            table: "issues");

        migrationBuilder.DropColumn(
            name: "Message",
            table: "issues");

        migrationBuilder.DropColumn(
            name: "RuleId",
            table: "issues");

        migrationBuilder.DropColumn(
            name: "Severity",
            table: "issues");

        migrationBuilder.DropColumn(
            name: "Complexity",
            table: "findings");

        migrationBuilder.DropColumn(
            name: "DependencyPaths",
            table: "findings");

        migrationBuilder.DropColumn(
            name: "Snippet",
            table: "findings");

        migrationBuilder.Sql(
            """
            ALTER TABLE package_metadata
                ALTER COLUMN "Ecosystem" TYPE smallint USING CASE "Ecosystem"
                    WHEN 'NuGet' THEN 0::smallint
                    WHEN 'Npm' THEN 1::smallint
                END;

            ALTER TABLE issues
                ALTER COLUMN "Status" TYPE smallint USING CASE "Status"
                    WHEN 'Open' THEN 0::smallint
                    WHEN 'Fixed' THEN 1::smallint
                    WHEN 'FalsePositive' THEN 2::smallint
                    WHEN 'WontFix' THEN 3::smallint
                END;

            ALTER TABLE findings
                ALTER COLUMN "Severity" TYPE smallint USING CASE "Severity"
                    WHEN 'Info' THEN 0::smallint
                    WHEN 'Low' THEN 1::smallint
                    WHEN 'Medium' THEN 2::smallint
                    WHEN 'High' THEN 3::smallint
                    WHEN 'Critical' THEN 4::smallint
                END,
                ALTER COLUMN "Kind" TYPE smallint USING CASE "Kind"
                    WHEN 'Sast' THEN 0::smallint
                    WHEN 'Sca' THEN 1::smallint
                    WHEN 'Secret' THEN 2::smallint
                END;

            ALTER TABLE analyses
                ALTER COLUMN "GateStatus" TYPE smallint USING CASE "GateStatus"
                    WHEN 'Passed' THEN 0::smallint
                    WHEN 'Failed' THEN 1::smallint
                END;

            ALTER TABLE advisory_sync_states
                ALTER COLUMN "Ecosystem" TYPE smallint USING CASE "Ecosystem"
                    WHEN 'NuGet' THEN 0::smallint
                    WHEN 'Npm' THEN 1::smallint
                END;

            ALTER TABLE advisory_packages
                ALTER COLUMN "Ecosystem" TYPE smallint USING CASE "Ecosystem"
                    WHEN 'NuGet' THEN 0::smallint
                    WHEN 'Npm' THEN 1::smallint
                END;

            ALTER TABLE advisories
                ALTER COLUMN "Severity" TYPE smallint USING CASE "Severity"
                    WHEN 'Info' THEN 0::smallint
                    WHEN 'Low' THEN 1::smallint
                    WHEN 'Medium' THEN 2::smallint
                    WHEN 'High' THEN 3::smallint
                    WHEN 'Critical' THEN 4::smallint
                END;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_findings_ComplexityHash",
            table: "findings",
            column: "ComplexityHash",
            filter: "\"ComplexityHash\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_findings_DependencyPathsHash",
            table: "findings",
            column: "DependencyPathsHash",
            filter: "\"DependencyPathsHash\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_findings_SnippetHash",
            table: "findings",
            column: "SnippetHash",
            filter: "\"SnippetHash\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_analyses_DependencySnapshotId",
            table: "analyses",
            column: "DependencySnapshotId",
            filter: "\"DependencySnapshotId\" IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_analyses_dependency_snapshots_DependencySnapshotId",
            table: "analyses",
            column: "DependencySnapshotId",
            principalTable: "dependency_snapshots",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_findings_content_blobs_ComplexityHash",
            table: "findings",
            column: "ComplexityHash",
            principalTable: "content_blobs",
            principalColumn: "Hash",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_findings_content_blobs_DependencyPathsHash",
            table: "findings",
            column: "DependencyPathsHash",
            principalTable: "content_blobs",
            principalColumn: "Hash",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_findings_content_blobs_SnippetHash",
            table: "findings",
            column: "SnippetHash",
            principalTable: "content_blobs",
            principalColumn: "Hash",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_analyses_dependency_snapshots_DependencySnapshotId",
            table: "analyses");

        migrationBuilder.DropForeignKey(
            name: "FK_findings_content_blobs_ComplexityHash",
            table: "findings");

        migrationBuilder.DropForeignKey(
            name: "FK_findings_content_blobs_DependencyPathsHash",
            table: "findings");

        migrationBuilder.DropForeignKey(
            name: "FK_findings_content_blobs_SnippetHash",
            table: "findings");

        migrationBuilder.DropIndex(
            name: "IX_findings_ComplexityHash",
            table: "findings");

        migrationBuilder.DropIndex(
            name: "IX_findings_DependencyPathsHash",
            table: "findings");

        migrationBuilder.DropIndex(
            name: "IX_findings_SnippetHash",
            table: "findings");

        migrationBuilder.DropIndex(
            name: "IX_analyses_DependencySnapshotId",
            table: "analyses");

        migrationBuilder.Sql(
            """
            ALTER TABLE package_metadata
                ALTER COLUMN "Ecosystem" TYPE character varying(20) USING CASE "Ecosystem"
                    WHEN 0 THEN 'NuGet'
                    WHEN 1 THEN 'Npm'
                END;

            ALTER TABLE issues
                ALTER COLUMN "Status" TYPE character varying(20) USING CASE "Status"
                    WHEN 0 THEN 'Open'
                    WHEN 1 THEN 'Fixed'
                    WHEN 2 THEN 'FalsePositive'
                    WHEN 3 THEN 'WontFix'
                END;

            ALTER TABLE findings
                ALTER COLUMN "Severity" TYPE character varying(20) USING CASE "Severity"
                    WHEN 0 THEN 'Info'
                    WHEN 1 THEN 'Low'
                    WHEN 2 THEN 'Medium'
                    WHEN 3 THEN 'High'
                    WHEN 4 THEN 'Critical'
                END,
                ALTER COLUMN "Kind" TYPE character varying(20) USING CASE "Kind"
                    WHEN 0 THEN 'Sast'
                    WHEN 1 THEN 'Sca'
                    WHEN 2 THEN 'Secret'
                END;

            ALTER TABLE analyses
                ALTER COLUMN "GateStatus" TYPE character varying(20) USING CASE "GateStatus"
                    WHEN 0 THEN 'Passed'
                    WHEN 1 THEN 'Failed'
                END;

            ALTER TABLE advisory_sync_states
                ALTER COLUMN "Ecosystem" TYPE character varying(20) USING CASE "Ecosystem"
                    WHEN 0 THEN 'NuGet'
                    WHEN 1 THEN 'Npm'
                END;

            ALTER TABLE advisory_packages
                ALTER COLUMN "Ecosystem" TYPE character varying(20) USING CASE "Ecosystem"
                    WHEN 0 THEN 'NuGet'
                    WHEN 1 THEN 'Npm'
                END;

            ALTER TABLE advisories
                ALTER COLUMN "Severity" TYPE character varying(20) USING CASE "Severity"
                    WHEN 0 THEN 'Info'
                    WHEN 1 THEN 'Low'
                    WHEN 2 THEN 'Medium'
                    WHEN 3 THEN 'High'
                    WHEN 4 THEN 'Critical'
                END;
            """);

        migrationBuilder.AddColumn<string>(
            name: "FilePath",
            table: "issues",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Message",
            table: "issues",
            type: "character varying(4000)",
            maxLength: 4000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "RuleId",
            table: "issues",
            type: "character varying(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Severity",
            table: "issues",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Complexity",
            table: "findings",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DependencyPaths",
            table: "findings",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Snippet",
            table: "findings",
            type: "character varying(64000)",
            maxLength: 64000,
            nullable: true);

        migrationBuilder.Sql(
            """
            UPDATE findings f
            SET "Snippet" = (SELECT b."Content" FROM content_blobs b WHERE b."Hash" = f."SnippetHash"),
                "DependencyPaths" = (SELECT b."Content"::jsonb FROM content_blobs b WHERE b."Hash" = f."DependencyPathsHash"),
                "Complexity" = (SELECT b."Content"::jsonb FROM content_blobs b WHERE b."Hash" = f."ComplexityHash")
            WHERE f."SnippetHash" IS NOT NULL OR f."DependencyPathsHash" IS NOT NULL OR f."ComplexityHash" IS NOT NULL;
            """);

        migrationBuilder.CreateTable(
            name: "dependencies",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AnalysisId = table.Column<Guid>(type: "uuid", nullable: false),
                DependsOn = table.Column<List<string>>(type: "text[]", nullable: false),
                Ecosystem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                IsDirect = table.Column<bool>(type: "boolean", nullable: false),
                ManifestPath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Version = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_dependencies", x => x.Id);
                table.ForeignKey(
                    name: "FK_dependencies_analyses_AnalysisId",
                    column: x => x.AnalysisId,
                    principalTable: "analyses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_dependencies_AnalysisId",
            table: "dependencies",
            column: "AnalysisId");

        migrationBuilder.DropTable(
            name: "content_blobs");

        migrationBuilder.DropTable(
            name: "dependency_snapshots");

        migrationBuilder.DropColumn(
            name: "ComplexityHash",
            table: "findings");

        migrationBuilder.DropColumn(
            name: "DependencyPathsHash",
            table: "findings");

        migrationBuilder.DropColumn(
            name: "SnippetHash",
            table: "findings");

        migrationBuilder.DropColumn(
            name: "DependencySnapshotId",
            table: "analyses");
    }
}
