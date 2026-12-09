using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Ratings;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// The students' dish ratings (R31, D65): one row per order and dish, outside the <c>Order</c> aggregate. No concurrency
/// token: the last rating wins. No foreign key to the dish, as an order line has none (R13 keeps a rated dish anyway).
/// </summary>
internal sealed class DishRatingConfiguration : IEntityTypeConfiguration<DishRating>
{
    public void Configure(EntityTypeBuilder<DishRating> builder)
    {
        builder.ToTable("DishRatings");
        builder.HasKey(rating => rating.Id);
        builder.Property(rating => rating.Id).ValueGeneratedNever();
        builder.Property(rating => rating.OrderId);
        builder.Property(rating => rating.StudentId);
        builder.Property(rating => rating.MenuItemId);
        builder.Property(rating => rating.Liked);
        builder.Property(rating => rating.RatedAtUtc);

        // One rating per dish of an order: a second first rating at once is a Concurrency.Conflict at save.
        builder.HasIndex(rating => new { rating.OrderId, rating.MenuItemId }).IsUnique();

        // The period report counts a dish's ratings (route 30).
        builder.HasIndex(rating => rating.MenuItemId);

        // Deleting an order deletes its ratings.
        builder.HasOne<Order>().WithMany().HasForeignKey(rating => rating.OrderId).IsRequired().OnDelete(DeleteBehavior.Cascade);
    }
}
