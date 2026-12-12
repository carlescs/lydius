using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261209214058_AddPasskeysEnabledSetting : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Passkeys stay on for servers that already have settings (ADR 0054). New rows get true from the entity.
        migrationBuilder.AddColumn<bool>(
            name: "PasskeysEnabled",
            table: "server_settings",
            type: "boolean",
            nullable: false,
            defaultValue: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PasskeysEnabled",
            table: "server_settings");
    }
}
