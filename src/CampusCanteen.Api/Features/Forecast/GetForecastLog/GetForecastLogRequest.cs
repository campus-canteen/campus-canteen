namespace CampusCanteen.Api.Features.Forecast.GetForecastLog;

/// <summary>The <c>from</c> and <c>to</c> dates from the query string (<c>yyyy-MM-dd</c>, canteen-local days).</summary>
public sealed record GetForecastLogRequest(DateOnly? From, DateOnly? To)
{
    public GetForecastLogQuery ToQuery() => new(From, To);
}
