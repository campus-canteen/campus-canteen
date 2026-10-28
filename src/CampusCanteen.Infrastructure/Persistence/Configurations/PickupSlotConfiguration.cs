using CampusCanteen.Domain.DailyMenus;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

internal sealed class PickupSlotConfiguration : IEntityTypeConfiguration<PickupSlot>
{
    public void Configure(EntityTypeBuilder<PickupSlot> builder)
    {
        builder.ToTable("PickupSlots");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.ComplexProperty(s => s.Window, window =>
        {
            window.Property(w => w.Start).HasColumnName("WindowStart");
            window.Property(w => w.End).HasColumnName("WindowEnd");
        });
        builder.Property(s => s.Capacity);
        builder.Property(s => s.Booked);

        // R3/R5: the per-slot concurrency token, renewed by the DbContext on every change (D14).
        builder.Property<Guid>(CampusCanteenDbContext.VersionProperty).IsConcurrencyToken();
    }
}
