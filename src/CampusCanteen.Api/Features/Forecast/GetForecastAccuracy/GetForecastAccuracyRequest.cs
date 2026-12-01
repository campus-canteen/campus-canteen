namespace CampusCanteen.Api.Features.Forecast.GetForecastAccuracy;

/// <summary>The <c>days</c> requested for the one-working-day-ahead comparison; defaults to 10.</summary>
public sealed record GetForecastAccuracyRequest(int? Days)
{
    public const int DefaultDays = 10;

    public GetForecastAccuracyQuery ToQuery() => new(Days ?? DefaultDays);
}
