using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261202193820_AddAnalyses : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "MainBranch",
            table: "projects",
            type: "character varying(255)",
            maxLength: 255,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "TokenHash",
            table: "projects",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateTable(
            name: "branches",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                IsMain = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_branches", x => x.Id);
                table.ForeignKey(
                    name: "FK_branches_projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "analyses",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                CommitSha = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                BaselineAnalysisId = table.Column<Guid>(type: "uuid", nullable: true),
                GateStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                GateReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                NewIssues = table.Column<int>(type: "integer", nullable: false),
                ExistingIssues = table.Column<int>(type: "integer", nullable: false),
                FixedIssues = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_analyses", x => x.Id);
                table.ForeignKey(
                    name: "FK_analyses_analyses_BaselineAnalysisId",
                    column: x => x.BaselineAnalysisId,
                    principalTable: "analyses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_analyses_branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "issues",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                Fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                RuleId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                FilePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Message = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                FirstSeenAnalysisId = table.Column<Guid>(type: "uuid", nullable: false),
                LastSeenAnalysisId = table.Column<Guid>(type: "uuid", nullable: false),
                FixedInAnalysisId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_issues", x => x.Id);
                table.ForeignKey(
                    name: "FK_issues_branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_issues_projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "dependencies",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AnalysisId = table.Column<Guid>(type: "uuid", nullable: false),
                Ecosystem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Version = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                IsDirect = table.Column<bool>(type: "boolean", nullable: false),
                ManifestPath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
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

        migrationBuilder.CreateTable(
            name: "findings",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AnalysisId = table.Column<Guid>(type: "uuid", nullable: false),
                Fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                RuleId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                FilePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Line = table.Column<int>(type: "integer", nullable: true),
                Message = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                HelpUri = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                IsNew = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_findings", x => x.Id);
                table.ForeignKey(
                    name: "FK_findings_analyses_AnalysisId",
                    column: x => x.AnalysisId,
                    principalTable: "analyses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        // Projects created before tokens existed get an unusable random hash; rotate their token to use them.
        migrationBuilder.Sql("""UPDATE projects SET "TokenHash" = md5(random()::text) || md5(random()::text) WHERE "TokenHash" = '';""");

        migrationBuilder.CreateIndex(
            name: "IX_projects_TokenHash",
            table: "projects",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_analyses_BaselineAnalysisId",
            table: "analyses",
            column: "BaselineAnalysisId");

        migrationBuilder.CreateIndex(
            name: "IX_analyses_BranchId_CreatedAt",
            table: "analyses",
            columns: new[] { "BranchId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_branches_ProjectId_Name",
            table: "branches",
            columns: new[] { "ProjectId", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_dependencies_AnalysisId",
            table: "dependencies",
            column: "AnalysisId");

        migrationBuilder.CreateIndex(
            name: "IX_findings_AnalysisId_Fingerprint",
            table: "findings",
            columns: new[] { "AnalysisId", "Fingerprint" });

        migrationBuilder.CreateIndex(
            name: "IX_issues_BranchId_Fingerprint",
            table: "issues",
            columns: new[] { "BranchId", "Fingerprint" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_issues_ProjectId_Status",
            table: "issues",
            columns: new[] { "ProjectId", "Status" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "dependencies");

        migrationBuilder.DropTable(
            name: "findings");

        migrationBuilder.DropTable(
            name: "issues");

        migrationBuilder.DropTable(
            name: "analyses");

        migrationBuilder.DropTable(
            name: "branches");

        migrationBuilder.DropIndex(
            name: "IX_projects_TokenHash",
            table: "projects");

        migrationBuilder.DropColumn(
            name: "MainBranch",
            table: "projects");

        migrationBuilder.DropColumn(
            name: "TokenHash",
            table: "projects");
    }
}
