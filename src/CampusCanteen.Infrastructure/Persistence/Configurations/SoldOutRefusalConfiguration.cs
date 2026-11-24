using CampusCanteen.Domain.DailyMenus;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>
/// Demand a sold-out dish turned away (R19, D47): one row per menu date, dish and student, written once, never updated.
/// The key is that triple, so a retry cannot add a second row; it starts with the date, which every read filters on.
/// </summary>
internal sealed class SoldOutRefusalConfiguration : IEntityTypeConfiguration<SoldOutRefusal>
{
    public void Configure(EntityTypeBuilder<SoldOutRefusal> builder)
    {
        builder.ToTable("SoldOutRefusals");
        builder.HasKey(refusal => new { refusal.MenuDate, refusal.MenuItemId, refusal.StudentId });
    }
}
