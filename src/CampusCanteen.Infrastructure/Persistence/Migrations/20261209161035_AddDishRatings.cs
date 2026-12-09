using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261209161035_AddDishRatings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DishRatings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                OrderId = table.Column<Guid>(type: "TEXT", nullable: false),
                StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                MenuItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                Liked = table.Column<bool>(type: "INTEGER", nullable: false),
                RatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DishRatings", x => x.Id);
                table.ForeignKey(
                    name: "FK_DishRatings_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DishRatings_MenuItemId",
            table: "DishRatings",
            column: "MenuItemId");

        migrationBuilder.CreateIndex(
            name: "IX_DishRatings_OrderId_MenuItemId",
            table: "DishRatings",
            columns: new[] { "OrderId", "MenuItemId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DishRatings");
    }
}
