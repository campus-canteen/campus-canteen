using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// The students' notifications (D70), also the outbox the background service sends from. No concurrency token: only
/// the student marks one read, and only the background service changes its email state.
/// </summary>
internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(notification => notification.Id);
        builder.Property(notification => notification.Id).ValueGeneratedNever();
        builder.Property(notification => notification.AccountId);
        builder.Property(notification => notification.Kind);
        builder.Property(notification => notification.CreatedAtUtc);
        builder.Property(notification => notification.ReadAtUtc);
        builder.Property(notification => notification.EmailState);
        builder.Property(notification => notification.EmailAttempts);
        builder.Property(notification => notification.MenuDate);
        builder.Property(notification => notification.MenuItemId);
        builder.Property(notification => notification.DishName).HasMaxLength(200);
        builder.Property(notification => notification.OrderId);
        builder.Property(notification => notification.Amount);
        builder.Ignore(notification => notification.IsRead);

        // The centre lists a student's newest first.
        builder.HasIndex(notification => new { notification.AccountId, notification.CreatedAtUtc });

        // The background service reads the emails still to send.
        builder.HasIndex(notification => notification.EmailState);

        // An undone no-show removes its notification (R27, D70).
        builder.HasIndex(notification => notification.OrderId);

        // One reminder per student and day, even from two background services at once (D70).
        builder.HasIndex(notification => new { notification.AccountId, notification.MenuDate })
            .IsUnique()
            .HasFilter($"\"Kind\" = {(int)NotificationKind.CutoffReminder}")
            .HasDatabaseName("IX_Notifications_OneReminderPerDay");

        // Deleting an account deletes its notifications (R37, D70).
        builder.HasOne<Account>().WithMany().HasForeignKey(notification => notification.AccountId).IsRequired().OnDelete(DeleteBehavior.Cascade);
    }
}
