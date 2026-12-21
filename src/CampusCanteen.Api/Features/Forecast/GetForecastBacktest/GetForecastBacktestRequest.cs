namespace CampusCanteen.Api.Features.Forecast.GetForecastBacktest;

/// <summary>The <c>weeks</c> requested for the weekly comparison; defaults to 6.</summary>
public sealed record GetForecastBacktestRequest(int? Weeks)
{
    public const int DefaultWeeks = 6;

    public GetForecastBacktestQuery ToQuery() => new(Weeks ?? DefaultWeeks);
}
