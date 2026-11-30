namespace CampusCanteen.Api.Features.Forecast.GetForecastLog;

/// <summary>The canteen-local days of the log to download, both included; <c>null</c> when the query string had none.</summary>
public sealed record GetForecastLogQuery(DateOnly? From, DateOnly? To);
