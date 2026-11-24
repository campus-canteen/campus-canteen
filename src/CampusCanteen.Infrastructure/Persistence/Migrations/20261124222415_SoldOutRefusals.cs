using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SoldOutRefusals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SoldOutRefusals",
                columns: table => new
                {
                    MenuDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    MenuItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                    StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Portions = table.Column<int>(type: "INTEGER", nullable: false),
                    AtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoldOutRefusals", x => new { x.MenuDate, x.MenuItemId, x.StudentId });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SoldOutRefusals");
        }
    }
}
