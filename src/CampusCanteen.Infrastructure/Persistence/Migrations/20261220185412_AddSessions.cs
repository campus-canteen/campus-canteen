using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261220185412_AddSessions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AccountSessions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                AccountId = table.Column<Guid>(type: "TEXT", nullable: false),
                Device = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                SignedInAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                LastSeenAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccountSessions", x => x.Id);
                table.ForeignKey(
                    name: "FK_AccountSessions_Accounts_AccountId",
                    column: x => x.AccountId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AccountSessions_AccountId",
            table: "AccountSessions",
            column: "AccountId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AccountSessions");
    }
}
