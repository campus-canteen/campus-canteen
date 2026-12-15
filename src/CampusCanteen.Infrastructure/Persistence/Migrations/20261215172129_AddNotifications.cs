using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215172129_AddNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "EmailNotifications",
            table: "Accounts",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                AccountId = table.Column<Guid>(type: "TEXT", nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ReadAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                EmailState = table.Column<int>(type: "INTEGER", nullable: false),
                EmailAttempts = table.Column<int>(type: "INTEGER", nullable: false),
                MenuDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                MenuItemId = table.Column<Guid>(type: "TEXT", nullable: true),
                DishName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                OrderId = table.Column<Guid>(type: "TEXT", nullable: true),
                Amount = table.Column<decimal>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notifications_Accounts_AccountId",
                    column: x => x.AccountId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WaitlistEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                MenuDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                MenuItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WaitlistEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_WaitlistEntries_Accounts_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_AccountId_CreatedAtUtc",
            table: "Notifications",
            columns: new[] { "AccountId", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_EmailState",
            table: "Notifications",
            column: "EmailState");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_OneReminderPerDay",
            table: "Notifications",
            columns: new[] { "AccountId", "MenuDate" },
            unique: true,
            filter: "\"Kind\" = 2");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_OrderId",
            table: "Notifications",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_WaitlistEntries_MenuDate_MenuItemId",
            table: "WaitlistEntries",
            columns: new[] { "MenuDate", "MenuItemId" });

        migrationBuilder.CreateIndex(
            name: "IX_WaitlistEntries_StudentId_MenuDate_MenuItemId",
            table: "WaitlistEntries",
            columns: new[] { "StudentId", "MenuDate", "MenuItemId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Notifications");

        migrationBuilder.DropTable(
            name: "WaitlistEntries");

        migrationBuilder.DropColumn(
            name: "EmailNotifications",
            table: "Accounts");
    }
}
