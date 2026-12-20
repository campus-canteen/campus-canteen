using CampusCanteen.Domain.Audit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// The audit log (R45, D78): one row per staff action, only ever added. No foreign key and no concurrency token: an
/// entry outlives the dish, menu or account it names (as the wallets' ledger, D66), and nothing changes it. The action
/// and the role are stored as numbers, never renumbered.
/// </summary>
internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.AtUtc);
        builder.Property(entry => entry.ActorId);
        builder.Property(entry => entry.Action);
        builder.Property(entry => entry.TargetId);
        builder.Property(entry => entry.TargetLabel).HasMaxLength(AuditEntry.TargetLabelMaxLength);
        builder.Property(entry => entry.Amount);
        builder.Property(entry => entry.PreviousAmount);
        builder.Property(entry => entry.Role);
        builder.Property(entry => entry.IsActive);

        // The administrator reads a period, newest first.
        builder.HasIndex(entry => entry.AtUtc);
    }
}
