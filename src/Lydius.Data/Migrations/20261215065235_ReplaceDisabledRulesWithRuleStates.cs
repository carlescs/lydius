using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261215065235_ReplaceDisabledRulesWithRuleStates : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "RuleStates",
            table: "server_settings",
            type: "jsonb",
            nullable: false,
            defaultValueSql: "'{}'::jsonb");

        migrationBuilder.AddColumn<string>(
            name: "RuleStates",
            table: "projects",
            type: "jsonb",
            nullable: false,
            defaultValueSql: "'{}'::jsonb");

        // Every rule a project turned off stays off, as its own choice (ADR 0069).
        migrationBuilder.Sql(
            """
            UPDATE projects
            SET "RuleStates" = (SELECT jsonb_object_agg(rule, 'Disabled') FROM unnest("DisabledRules") AS rule)
            WHERE cardinality("DisabledRules") > 0;
            """);

        migrationBuilder.DropColumn(
            name: "DisabledRules",
            table: "projects");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<List<string>>(
            name: "DisabledRules",
            table: "projects",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'::text[]");

        // Rules turned on have no place in the old column: they go back to running by default.
        migrationBuilder.Sql(
            """
            UPDATE projects
            SET "DisabledRules" = ARRAY(
                SELECT state.key FROM jsonb_each_text("RuleStates") AS state WHERE state.value = 'Disabled' ORDER BY state.key);
            """);

        migrationBuilder.DropColumn(
            name: "RuleStates",
            table: "server_settings");

        migrationBuilder.DropColumn(
            name: "RuleStates",
            table: "projects");
    }
}
