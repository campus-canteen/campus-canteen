namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

/// <summary>The day to report on; <c>null</c> when the query string had no date.</summary>
public sealed record GetDailyReportQuery(DateOnly? Date);
