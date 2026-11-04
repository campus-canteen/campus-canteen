using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="IDailyReportReader"/> that holds the reports a test gives it and honours the interface's contract:
/// <c>DailyMenu.NotFound</c> for a date it has no report for.
/// </summary>
public sealed class FakeDailyReportReader(params DailyReport[] reports) : IDailyReportReader
{
    public Task<Result<DailyReport>> GetAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var report = Array.Find(reports, candidate => candidate.Date == date);
        return Task.FromResult(report is null ? DailyMenuErrors.NotFoundForDate(date) : Result<DailyReport>.Success(report));
    }
}
