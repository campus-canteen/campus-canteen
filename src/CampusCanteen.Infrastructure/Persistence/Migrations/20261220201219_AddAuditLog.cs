using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261220201219_AddAuditLog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                AtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ActorId = table.Column<Guid>(type: "TEXT", nullable: false),
                Action = table.Column<int>(type: "INTEGER", nullable: false),
                TargetId = table.Column<Guid>(type: "TEXT", nullable: true),
                TargetLabel = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                Amount = table.Column<decimal>(type: "TEXT", nullable: true),
                PreviousAmount = table.Column<decimal>(type: "TEXT", nullable: true),
                Role = table.Column<int>(type: "INTEGER", nullable: true),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditEntries", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditEntries_AtUtc",
            table: "AuditEntries",
            column: "AtUtc");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditEntries");
    }
}
