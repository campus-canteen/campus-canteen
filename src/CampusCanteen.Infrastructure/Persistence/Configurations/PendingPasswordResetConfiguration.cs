using CampusCanteen.Domain.Accounts;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>The password resets waiting for their code (R25, D58): one per account, deleted with it.</summary>
internal sealed class PendingPasswordResetConfiguration : IEntityTypeConfiguration<PendingPasswordReset>
{
    public void Configure(EntityTypeBuilder<PendingPasswordReset> builder)
    {
        builder.ToTable("PendingPasswordResets");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        // One reset per account; a new code replaces the old one in the same row.
        builder.HasIndex(r => r.AccountId).IsUnique();
        builder.HasOne<Account>().WithMany().HasForeignKey(r => r.AccountId).IsRequired().OnDelete(DeleteBehavior.Cascade);

        builder.Property(r => r.CodeHash).IsRequired();
        builder.Property(r => r.SentAtUtc).IsRequired();
        builder.Property(r => r.ExpiresAtUtc).IsRequired();
        builder.Property(r => r.FailedAttempts).IsRequired();

        // D14, as PendingRegistrations: two requests that read the same reset (two wrong codes at once, a code and a new
        // code) cannot both save, so parallel guesses cannot pass the attempt limit unnoticed.
        builder.Property<Guid>(CampusCanteenDbContext.VersionProperty).IsConcurrencyToken();
    }
}
