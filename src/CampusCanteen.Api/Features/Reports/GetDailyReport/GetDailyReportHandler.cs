using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

/// <summary>UC-09: the day's dishes, portions and pickup slots for the manager, read without loading any aggregate.</summary>
public sealed class GetDailyReportHandler(IDailyReportReader reports)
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
        return report.IsSuccess ? GetDailyReportResponse.From(report.Value) : report.Error;
    }
}
