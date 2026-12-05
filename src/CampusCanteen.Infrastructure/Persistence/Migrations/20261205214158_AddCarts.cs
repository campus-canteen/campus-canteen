using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261205214158_AddCarts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Carts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                MenuDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                PickupStart = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Lines = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Carts", x => x.Id);
                table.ForeignKey(
                    name: "FK_Carts_Accounts_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Carts_StudentId_MenuDate",
            table: "Carts",
            columns: new[] { "StudentId", "MenuDate" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Carts");
    }
}
