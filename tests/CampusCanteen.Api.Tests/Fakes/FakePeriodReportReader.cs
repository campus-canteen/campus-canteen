using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="IPeriodReportReader"/> that returns the <see cref="PeriodReport"/> a test gives it (empty by default) and
/// records the range it was asked for in <see cref="LastRange"/>.
/// </summary>
public sealed class FakePeriodReportReader(PeriodReport? report = null) : IPeriodReportReader
{
    public (DateOnly From, DateOnly To)? LastRange { get; private set; }

    public Task<PeriodReport> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        LastRange = (from, to);
        return Task.FromResult(report ?? new PeriodReport([], []));
    }
}
