namespace CampusCanteen.Api.Features.Reports.GetPeriodReport;

/// <summary>The inclusive canteen-local date range from the query string (<c>yyyy-MM-dd</c>), bound with <c>[AsParameters]</c>.</summary>
public sealed record GetPeriodReportRequest(DateOnly? From, DateOnly? To)
{
    public GetPeriodReportQuery ToQuery() => new(From, To);
}
