using CampusCanteen.Domain.Wallets;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>One ledger line (D66). Its reference is unique across every wallet, so the same entry is never written twice.</summary>
internal sealed class WalletEntryConfiguration : IEntityTypeConfiguration<WalletEntry>
{
    public const int ReferenceMaxLength = 100;

    public void Configure(EntityTypeBuilder<WalletEntry> builder)
    {
        builder.ToTable("WalletEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.Kind);
        builder.Property(entry => entry.Amount);
        builder.Property(entry => entry.Reference).HasMaxLength(ReferenceMaxLength).IsRequired();
        builder.Property(entry => entry.CreatedAtUtc);
        builder.Property(entry => entry.OrderId);
        builder.Property(entry => entry.ByAccountId);

        builder.HasIndex(entry => entry.Reference).IsUnique();
        builder.HasIndex(entry => entry.OrderId);
    }
}
