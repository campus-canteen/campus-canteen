using CampusCanteen.Domain.MenuItems;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

internal sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("MenuItems");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        // R12: unique, case-insensitive name. NOCASE also makes "Soup" = "soup" in every query on this column.
        builder.Property(m => m.Name).IsRequired().UseCollation("NOCASE");
        builder.HasIndex(m => m.Name).IsUnique();

        builder.Property(m => m.Category).IsRequired();
        builder.Property(m => m.IsActive);

        // R21: optional text, stored empty when none. R22: the set of allergens as one integer of flags (no join table).
        builder.Property(m => m.Description).IsRequired().HasMaxLength(MenuItem.DescriptionMaxLength);
        builder.Property(m => m.Allergens).IsRequired();
        builder.Property(m => m.Price)
            .HasConversion(price => price.Amount, amount => Price.Create(amount).Value)
            .IsRequired();
    }
}
