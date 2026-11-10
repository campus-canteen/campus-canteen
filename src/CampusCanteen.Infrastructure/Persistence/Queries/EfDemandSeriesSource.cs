using CampusCanteen.Forecasting;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Queries;

/// <summary>
/// The forecast's daily series (README §8.4, D6): the portions of non-cancelled orders per menu date, summed in SQL from
/// <see cref="DemandQueries.CountedLines"/>, the same counting <c>GetDailyReport</c> uses. Read-only.
/// </summary>
public sealed class EfDemandSeriesSource(CampusCanteenDbContext context) : IDemandSeriesSource
{
    public async Task<IReadOnlyList<DemandDay>> GetDailyTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var totals = await DemandQueries.CountedLines(context)
            .Where(line => line.MenuDate >= from && line.MenuDate <= to)
            .GroupBy(line => line.MenuDate)
            .Select(day => new { Date = day.Key, Portions = day.Sum(line => line.Quantity) })
            .OrderBy(day => day.Date)
            .ToListAsync(cancellationToken);

        return [.. totals.Select(day => new DemandDay(day.Date, day.Portions))];
    }
}
