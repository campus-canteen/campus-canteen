using CampusCanteen.Domain.Orders;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.StudentId);
        builder.Property(order => order.MenuDate);
        builder.Property(order => order.Status);
        builder.Property(order => order.PlacedAtUtc);

        // D66: stored as its number; the rows older than payments are AtCounter (0), the migration's default.
        builder.Property(order => order.Payment);
        builder.Ignore(order => order.Total);

        // Two transitions of one order (cancel, pickup, no-show) cannot both save: the second is a conflict (D14).
        builder.Property<Guid>(CampusCanteenDbContext.VersionProperty).IsConcurrencyToken();

        builder.ComplexProperty(order => order.Pickup, pickup =>
        {
            pickup.Property(window => window.Start).HasColumnName("PickupStart");
            pickup.Property(window => window.End).HasColumnName("PickupEnd");
        });

        builder.HasIndex(order => new { order.StudentId, order.MenuDate })
            .IsUnique()
            .HasFilter($"\"Status\" <> {(int)OrderStatus.Cancelled}");
        builder.HasMany(order => order.Lines)
            .WithOne()
            .HasForeignKey("OrderId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(order => order.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
