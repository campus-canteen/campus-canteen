using CampusCanteen.Forecasting;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Infrastructure.Persistence.Configurations;

/// <summary>The teacher's optional AI log (README §10.8, D37): one row per forecast request, written once, never updated.</summary>
internal sealed class ForecastLogConfiguration : IEntityTypeConfiguration<ForecastLogEntry>
{
    public void Configure(EntityTypeBuilder<ForecastLogEntry> builder)
    {
        builder.ToTable("ForecastLogs");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.HasIndex(entry => entry.AtUtc);
    }
}
