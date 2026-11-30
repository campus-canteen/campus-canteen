using CampusCanteen.Forecasting;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Queries;

/// <summary>
/// Reads the <c>ForecastLogs</c> table (D37) for the administrator's CSV download: the rows of a UTC range over the
/// <c>AtUtc</c> index, oldest first. Read-only, untracked.
/// </summary>
public sealed class EfForecastLogReader(CampusCanteenDbContext context) : IForecastLogReader
{
    public async Task<IReadOnlyList<ForecastLogEntry>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await context.ForecastLogs.AsNoTracking()
            .Where(entry => entry.AtUtc >= fromUtc && entry.AtUtc < toUtc)
            .OrderBy(entry => entry.AtUtc)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
}
