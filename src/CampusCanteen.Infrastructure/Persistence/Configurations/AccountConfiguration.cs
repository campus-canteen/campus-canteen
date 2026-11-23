using CampusCanteen.Domain.Accounts;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        // R15: one account per email. Emails are stored lower case (Account.NormalizeEmail); NOCASE makes the index
        // refuse a differently-cased copy written by anything else too.
        builder.Property(a => a.Email).IsRequired().HasMaxLength(Account.MaxEmailLength).UseCollation("NOCASE");
        builder.HasIndex(a => a.Email).IsUnique();

        builder.Property(a => a.Name).IsRequired().HasMaxLength(Account.MaxNameLength);
        builder.Property(a => a.PasswordHash).IsRequired();

        // Stored as its number (AccountRole's values are fixed).
        builder.Property(a => a.Role).IsRequired();
    }
}
