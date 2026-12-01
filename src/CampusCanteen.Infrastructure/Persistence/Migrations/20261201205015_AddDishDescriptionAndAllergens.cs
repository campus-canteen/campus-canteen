using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201205015_AddDishDescriptionAndAllergens : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Allergens",
            table: "MenuItems",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "Description",
            table: "MenuItems",
            type: "TEXT",
            maxLength: 300,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Allergens",
            table: "MenuItems");

        migrationBuilder.DropColumn(
            name: "Description",
            table: "MenuItems");
    }
}
