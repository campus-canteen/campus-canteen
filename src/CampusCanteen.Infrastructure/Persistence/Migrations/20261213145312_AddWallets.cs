using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213145312_AddWallets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Payment",
            table: "Orders",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "UnitPrice",
            table: "OrderLines",
            type: "TEXT",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.Sql("UPDATE OrderLines SET UnitPrice = COALESCE((SELECT Price FROM MenuItems WHERE MenuItems.Id = OrderLines.MenuItemId), 0);");

        migrationBuilder.CreateTable(
            name: "Wallets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Wallets", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "WalletEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                Amount = table.Column<decimal>(type: "TEXT", nullable: false),
                Reference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                OrderId = table.Column<Guid>(type: "TEXT", nullable: true),
                ByAccountId = table.Column<Guid>(type: "TEXT", nullable: true),
                WalletId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WalletEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_WalletEntries_Wallets_WalletId",
                    column: x => x.WalletId,
                    principalTable: "Wallets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WalletEntries_OrderId",
            table: "WalletEntries",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_WalletEntries_Reference",
            table: "WalletEntries",
            column: "Reference",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_WalletEntries_WalletId",
            table: "WalletEntries",
            column: "WalletId");

        migrationBuilder.CreateIndex(
            name: "IX_Wallets_StudentId",
            table: "Wallets",
            column: "StudentId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "WalletEntries");

        migrationBuilder.DropTable(
            name: "Wallets");

        migrationBuilder.DropColumn(
            name: "Payment",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "UnitPrice",
            table: "OrderLines");
    }
}
