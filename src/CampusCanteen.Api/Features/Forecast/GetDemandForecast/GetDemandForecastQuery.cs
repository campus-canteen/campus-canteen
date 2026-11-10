namespace CampusCanteen.Api.Features.Forecast.GetDemandForecast;

/// <summary>How many working days after today to forecast (README §10.5; 1..10).</summary>
public sealed record GetDemandForecastQuery(int Days);
