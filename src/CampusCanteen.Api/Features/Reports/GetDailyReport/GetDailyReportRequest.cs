namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

/// <summary>The <c>date</c> from the query string (<c>yyyy-MM-dd</c>), bound with <c>[AsParameters]</c>.</summary>
public sealed record GetDailyReportRequest(DateOnly? Date)
{
    public GetDailyReportQuery ToQuery() => new(Date);
}
