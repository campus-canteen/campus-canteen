using CampusCanteen.Domain.Accounts;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>The sign-ups waiting for their code (R24, D53). No foreign key: the account does not exist yet.</summary>
internal sealed class PendingRegistrationConfiguration : IEntityTypeConfiguration<PendingRegistration>
{
    public void Configure(EntityTypeBuilder<PendingRegistration> builder)
    {
        builder.ToTable("PendingRegistrations");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        // One sign-up per email, stored lower case as an account's (R15); NOCASE as Accounts.Email.
        builder.Property(r => r.Email).IsRequired().HasMaxLength(Account.MaxEmailLength).UseCollation("NOCASE");
        builder.HasIndex(r => r.Email).IsUnique();

        builder.Property(r => r.Name).IsRequired().HasMaxLength(Account.MaxNameLength);
        builder.Property(r => r.PasswordHash).IsRequired();
        builder.Property(r => r.CodeHash).IsRequired();
        builder.Property(r => r.SentAtUtc).IsRequired();
        builder.Property(r => r.ExpiresAtUtc).IsRequired();
        builder.Property(r => r.FailedAttempts).IsRequired();

        // D14: two requests that read the same sign-up (two wrong codes at once, a code and a new code) cannot both save,
        // so parallel guesses cannot pass the attempt limit unnoticed.
        builder.Property<Guid>(CampusCanteenDbContext.VersionProperty).IsConcurrencyToken();
    }
}
