using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261220142406_AddFavourites : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FavouriteDishes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                MenuItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FavouriteDishes", x => x.Id);
                table.ForeignKey(
                    name: "FK_FavouriteDishes_Accounts_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_FavouriteDishes_MenuItems_MenuItemId",
                    column: x => x.MenuItemId,
                    principalTable: "MenuItems",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_FavouriteDishes_MenuItemId",
            table: "FavouriteDishes",
            column: "MenuItemId");

        migrationBuilder.CreateIndex(
            name: "IX_FavouriteDishes_StudentId_MenuItemId",
            table: "FavouriteDishes",
            columns: new[] { "StudentId", "MenuItemId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "FavouriteDishes");
    }
}
