using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Carts;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// The students' carts (D60): one row per student and menu date, the lines as one JSON column, since they are only ever
/// read and written with their cart. No concurrency token: the last save wins.
/// </summary>
internal sealed class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("Carts");
        builder.HasKey(cart => cart.Id);
        builder.Property(cart => cart.Id).ValueGeneratedNever();
        builder.Property(cart => cart.StudentId);
        builder.Property(cart => cart.MenuDate);
        builder.Property(cart => cart.PickupStart);
        builder.Property(cart => cart.UpdatedAtUtc);

        builder.HasIndex(cart => new { cart.StudentId, cart.MenuDate }).IsUnique();

        // Deleting an account deletes its carts (D60).
        builder.HasOne<Account>().WithMany().HasForeignKey(cart => cart.StudentId).IsRequired().OnDelete(DeleteBehavior.Cascade);

        builder.ComplexCollection<List<CartLine>, CartLine>("_lines", lines => lines.ToJson("Lines"));
        builder.Ignore(cart => cart.Lines);
    }
}
