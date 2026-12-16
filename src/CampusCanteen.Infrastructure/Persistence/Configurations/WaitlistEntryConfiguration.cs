using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Waitlists;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// The waitlists for sold-out dishes (D70): one row per student, menu date and dish. No foreign key to the dish (as
/// <c>SoldOutRefusals</c>); no concurrency token: an entry is only added or removed.
/// </summary>
internal sealed class WaitlistEntryConfiguration : IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.ToTable("WaitlistEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.StudentId);
        builder.Property(entry => entry.MenuDate);
        builder.Property(entry => entry.MenuItemId);
        builder.Property(entry => entry.CreatedAtUtc);

        // One entry per student, day and dish: a second join at once is a Concurrency.Conflict at save.
        builder.HasIndex(entry => new { entry.StudentId, entry.MenuDate, entry.MenuItemId }).IsUnique();

        // When a dish comes back, everyone waiting for it that day is read.
        builder.HasIndex(entry => new { entry.MenuDate, entry.MenuItemId });

        // Deleting an account deletes its entries (R37, D70).
        builder.HasOne<Account>().WithMany().HasForeignKey(entry => entry.StudentId).IsRequired().OnDelete(DeleteBehavior.Cascade);
    }
}
