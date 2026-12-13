using CampusCanteen.Domain.Wallets;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// The students' wallets (D66): one row per student, the ledger in <c>WalletEntries</c>. No foreign key to the account,
/// as orders have none: the ledger outlives a deleted account (D68), so the takings stay true.
/// </summary>
internal sealed class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("Wallets");
        builder.HasKey(wallet => wallet.Id);
        builder.Property(wallet => wallet.Id).ValueGeneratedNever();
        builder.Property(wallet => wallet.StudentId);
        builder.HasIndex(wallet => wallet.StudentId).IsUnique();
        builder.Ignore(wallet => wallet.Balance);

        // Two requests that both read the balance cannot both spend it: the second save is a conflict (D14, D66).
        builder.Property<Guid>(CampusCanteenDbContext.VersionProperty).IsConcurrencyToken();

        builder.HasMany(wallet => wallet.Entries)
            .WithOne()
            .HasForeignKey("WalletId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(wallet => wallet.Entries).HasField("_entries").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
