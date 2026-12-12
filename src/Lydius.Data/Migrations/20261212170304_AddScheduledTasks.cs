using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261212170304_AddScheduledTasks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "scheduled_tasks",
            columns: table => new
            {
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Status = table.Column<short>(type: "smallint", nullable: false),
                IntervalSeconds = table.Column<int>(type: "integer", nullable: false),
                LastStartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastFinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastOutcome = table.Column<short>(type: "smallint", nullable: true),
                LastSummary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                NextRunAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_scheduled_tasks", x => x.Name);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "scheduled_tasks");
    }
}
