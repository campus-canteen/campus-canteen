using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;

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

        // R18. The database default only makes the accounts that existed before the column active (migration
        // AdminAccounts). EF Core always writes the value itself (ValueGeneratedNever): left store-generated, every insert
        // became INSERT ... RETURNING, which under parallel inserts on a file database failed at once with "database is
        // locked" (the load test's arrangement), and an inserted false would have been dropped for the default.
        builder.Property(a => a.IsActive).IsRequired().HasDefaultValue(true).ValueGeneratedNever();

        // R26 (D58): a new random value at every password change; the session check compares the cookie's. The default
        // only lets the migration add the column (which then gives every existing row a random value of its own); the
        // domain always sets it (ValueGeneratedNever, as IsActive).
        builder.Property(a => a.SecurityStamp).IsRequired().HasMaxLength(64).HasDefaultValue(string.Empty).ValueGeneratedNever();

        // R17: only administrators have one (base32, upper case).
        builder.Property(a => a.TotpSecret);

        // D68: the chosen language (en, ro, fr), null until one is chosen; the hidden allergens as one integer, the same
        // flags as MenuItems.Allergens (R22), 0 (none) for every account older than the column. ValueGeneratedNever, as
        // IsActive: the domain always writes the value itself.
        builder.Property(a => a.PreferredLanguage).HasMaxLength(Account.MaxLanguageLength);
        builder.Property(a => a.HiddenAllergens).IsRequired().HasDefaultValue(Allergens.None).ValueGeneratedNever();

        // D70: the kinds of notification by email, as flags in one integer; none for the rows older than the column.
        builder.Property(a => a.EmailNotifications).IsRequired().HasDefaultValue(NotificationKind.None).ValueGeneratedNever();
    }
}
