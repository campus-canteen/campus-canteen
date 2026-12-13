using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

/// <summary>
/// UC-09: the day's dishes, portions and pickup slots for the manager, and the day's takings (D66), read without loading
/// any aggregate.
/// </summary>
public sealed class GetDailyReportHandler(IDailyReportReader reports, ITakingsReader takings)
    : IQueryHandler<GetDailyReportQuery, GetDailyReportResponse>
{
    public async Task<Result<GetDailyReportResponse>> HandleAsync(GetDailyReportQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Date is not { } date)
        {
            return DailyMenuErrors.DateRequired;
        }

        var report = await reports.GetAsync(date, cancellationToken);
        if (report.IsFailure)
        {
            return report.Error;
        }

        var money = await takings.GetAsync(date, date, cancellationToken);
        return GetDailyReportResponse.From(report.Value, money.SingleOrDefault() ?? DayTakings.None(date));
    }
}
