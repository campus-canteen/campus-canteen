using CampusCanteen.Domain.Accounts;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// The accounts' sessions (R44, D78): one row per sign-in. No concurrency token: a session is only added, seen and
/// removed. The foreign key cascades: deleting the account (R37) deletes its sessions.
/// </summary>
internal sealed class AccountSessionConfiguration : IEntityTypeConfiguration<AccountSession>
{
    public void Configure(EntityTypeBuilder<AccountSession> builder)
    {
        builder.ToTable("AccountSessions");
        builder.HasKey(session => session.Id);
        builder.Property(session => session.Id).ValueGeneratedNever();
        builder.Property(session => session.AccountId);
        builder.Property(session => session.Device).HasMaxLength(AccountSession.DeviceMaxLength);
        builder.Property(session => session.SignedInAtUtc);
        builder.Property(session => session.LastSeenAtUtc);

        // The account's list, and the removals by account.
        builder.HasIndex(session => session.AccountId);

        builder.HasOne<Account>().WithMany().HasForeignKey(session => session.AccountId).IsRequired().OnDelete(DeleteBehavior.Cascade);
    }
}
