namespace CampusCanteen.Api.Features.Reports.GetPeriodReport;

/// <summary>The inclusive canteen-local period to report on; <c>null</c> when a query parameter was omitted.</summary>
public sealed record GetPeriodReportQuery(DateOnly? From, DateOnly? To);
