using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213231201_AddProfile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "HiddenAllergens",
            table: "Accounts",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "PreferredLanguage",
            table: "Accounts",
            type: "TEXT",
            maxLength: 8,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "HiddenAllergens",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "PreferredLanguage",
            table: "Accounts");
    }
}
