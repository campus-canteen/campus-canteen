using CampusCanteen.Domain.DailyMenus;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

internal sealed class DailyMenuConfiguration : IEntityTypeConfiguration<DailyMenu>
{
    public void Configure(EntityTypeBuilder<DailyMenu> builder)
    {
        builder.ToTable("DailyMenus");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        // R9: one menu per date. The database enforces it even when two requests race.
        builder.Property(m => m.Date);
        builder.HasIndex(m => m.Date).IsUnique();

        // IsRequired: a child removed from the menu is deleted, not left behind with a NULL DailyMenuId.
        builder.HasMany(m => m.Entries).WithOne().HasForeignKey("DailyMenuId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Entries).HasField("_entries").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(m => m.Slots).WithOne().HasForeignKey("DailyMenuId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Slots).HasField("_slots").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
