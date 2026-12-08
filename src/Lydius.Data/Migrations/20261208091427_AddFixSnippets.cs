using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261208091427_AddFixSnippets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "fix_snippets",
            columns: table => new
            {
                AnalysisId = table.Column<Guid>(type: "uuid", nullable: false),
                FindingId = table.Column<long>(type: "bigint", nullable: false),
                SnippetStartLine = table.Column<int>(type: "integer", nullable: true),
                SnippetHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                FileRemoved = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_fix_snippets", x => new { x.AnalysisId, x.FindingId });
                table.ForeignKey(
                    name: "FK_fix_snippets_analyses_AnalysisId",
                    column: x => x.AnalysisId,
                    principalTable: "analyses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_fix_snippets_content_blobs_SnippetHash",
                    column: x => x.SnippetHash,
                    principalTable: "content_blobs",
                    principalColumn: "Hash",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_fix_snippets_findings_FindingId",
                    column: x => x.FindingId,
                    principalTable: "findings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_fix_snippets_FindingId",
            table: "fix_snippets",
            column: "FindingId");

        migrationBuilder.CreateIndex(
            name: "IX_fix_snippets_SnippetHash",
            table: "fix_snippets",
            column: "SnippetHash",
            filter: "\"SnippetHash\" IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "fix_snippets");
    }
}
