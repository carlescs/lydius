using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261204181954_AddIssueDismissals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "DismissalComment",
            table: "issues",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DismissedAt",
            table: "issues",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DismissedBy",
            table: "issues",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_issues_ProjectId_Fingerprint",
            table: "issues",
            columns: new[] { "ProjectId", "Fingerprint" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_issues_ProjectId_Fingerprint",
            table: "issues");

        migrationBuilder.DropColumn(
            name: "DismissalComment",
            table: "issues");

        migrationBuilder.DropColumn(
            name: "DismissedAt",
            table: "issues");

        migrationBuilder.DropColumn(
            name: "DismissedBy",
            table: "issues");
    }
}
