using CampusCanteen.Domain.Orders;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("OrderLines");
        builder.HasKey(line => line.Id);
        builder.Property(line => line.Id).ValueGeneratedNever();
        builder.Property(line => line.MenuItemId);
        builder.Property(line => line.Quantity);

        // D66: the price when the dish was ordered. The order's total is the sum of the lines, never stored.
        builder.Property(line => line.UnitPrice);
        builder.Ignore(line => line.Total);
    }
}
