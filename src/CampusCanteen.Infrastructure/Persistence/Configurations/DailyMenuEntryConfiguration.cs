using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

internal sealed class DailyMenuEntryConfiguration : IEntityTypeConfiguration<DailyMenuEntry>
{
    public void Configure(EntityTypeBuilder<DailyMenuEntry> builder)
    {
        builder.ToTable("DailyMenuEntries");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.MenuItemId);
        builder.Property(e => e.PortionsTotal);
        builder.Property(e => e.PortionsLeft);

        // R13 at database level too: a dish on a menu cannot be deleted.
        builder.HasOne<MenuItem>().WithMany().HasForeignKey(e => e.MenuItemId).OnDelete(DeleteBehavior.Restrict);

        // R4/R5: the per-dish concurrency token, renewed by the DbContext on every change (D14).
        builder.Property<Guid>(CampusCanteenDbContext.VersionProperty).IsConcurrencyToken();
    }
}
