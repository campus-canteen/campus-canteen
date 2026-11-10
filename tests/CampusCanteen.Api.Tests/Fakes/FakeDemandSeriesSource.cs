using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>The daily totals it is given, filtered to the range asked for, oldest first, as the EF source returns them.</summary>
public sealed class FakeDemandSeriesSource(params DemandDay[] days) : IDemandSeriesSource
{
    public Task<IReadOnlyList<DemandDay>> GetDailyTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DemandDay>>([.. days.Where(day => day.Date >= from && day.Date <= to).OrderBy(day => day.Date)]);
}
