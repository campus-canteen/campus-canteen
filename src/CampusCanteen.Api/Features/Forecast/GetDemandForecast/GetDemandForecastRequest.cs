namespace CampusCanteen.Api.Features.Forecast.GetDemandForecast;

/// <summary>The <c>days</c> from the query string; the brief's 5 when it is left out.</summary>
public sealed record GetDemandForecastRequest(int? Days)
{
    public const int DefaultDays = 5;

    public GetDemandForecastQuery ToQuery() => new(Days ?? DefaultDays);
}
