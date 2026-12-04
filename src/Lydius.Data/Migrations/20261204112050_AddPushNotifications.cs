using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lydius.Data.Migrations;

/// <inheritdoc />
public partial class _20261204112050_AddPushNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "NotifyMainGateFailed",
            table: "users",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "NotifyMergeRequestGateFailed",
            table: "users",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "push_subscriptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Endpoint = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                P256dh = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Auth = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastSentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_push_subscriptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_push_subscriptions_users_UserId",
                    column: x => x.UserId,
                    principalTable: "users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "web_push_keys",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                PublicKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                PrivateKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_web_push_keys", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_push_subscriptions_Endpoint",
            table: "push_subscriptions",
            column: "Endpoint",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_push_subscriptions_UserId",
            table: "push_subscriptions",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "push_subscriptions");

        migrationBuilder.DropTable(
            name: "web_push_keys");

        migrationBuilder.DropColumn(
            name: "NotifyMainGateFailed",
            table: "users");

        migrationBuilder.DropColumn(
            name: "NotifyMergeRequestGateFailed",
            table: "users");
    }
}
