using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Reports.GetPeriodReport;

/// <summary>
/// The kitchen's figures and the takings (D66) summed over an inclusive canteen-local date range for the manager, read
/// without loading any aggregate.
/// </summary>
public sealed class GetPeriodReportHandler(IPeriodReportReader reports, ITakingsReader takings)
    : IQueryHandler<GetPeriodReportQuery, GetPeriodReportResponse>
{
    public async Task<Result<GetPeriodReportResponse>> HandleAsync(GetPeriodReportQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query is not { From: { } from, To: { } to })
        {
            return ReportErrors.PeriodRequired;
        }

        if (from > to)
        {
            return ReportErrors.InvalidPeriod;
        }

        if (to.DayNumber - from.DayNumber >= ReportErrors.MaxPeriodDays)
        {
            return ReportErrors.PeriodTooLong;
        }

        var report = await reports.GetAsync(from, to, cancellationToken);
        var money = await takings.GetAsync(from, to, cancellationToken);
        return GetPeriodReportResponse.FromReport(from, to, report, money);
    }
}
