using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// The students' starred dishes (R43): one row per student and dish. No concurrency token: a star is only added or
/// removed. Both foreign keys cascade: deleting the account (R37) or the dish (R13 allows it only off every menu)
/// deletes its stars, so a star never points at nothing.
/// </summary>
internal sealed class FavouriteDishConfiguration : IEntityTypeConfiguration<FavouriteDish>
{
    public void Configure(EntityTypeBuilder<FavouriteDish> builder)
    {
        builder.ToTable("FavouriteDishes");
        builder.HasKey(favourite => favourite.Id);
        builder.Property(favourite => favourite.Id).ValueGeneratedNever();
        builder.Property(favourite => favourite.StudentId);
        builder.Property(favourite => favourite.MenuItemId);
        builder.Property(favourite => favourite.CreatedAtUtc);

        // One star per student and dish: a second star at once is a Concurrency.Conflict at save.
        builder.HasIndex(favourite => new { favourite.StudentId, favourite.MenuItemId }).IsUnique();

        builder.HasOne<Account>().WithMany().HasForeignKey(favourite => favourite.StudentId).IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MenuItem>().WithMany().HasForeignKey(favourite => favourite.MenuItemId).IsRequired().OnDelete(DeleteBehavior.Cascade);
    }
}
