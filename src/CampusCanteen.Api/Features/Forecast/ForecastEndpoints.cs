using CampusCanteen.Api.Features.Forecast.GetDemandForecast;

namespace CampusCanteen.Api.Features.Forecast;

public static class ForecastEndpoints
{
    /// <summary>
    /// The forecast under <c>/menu</c> in the version group (<c>/api/v1/menu/forecast</c>) and, once, under <c>/api</c>
    /// for the brief's own route (<c>/api/menu/forecast</c>, D17).
    /// </summary>
    public static IEndpointRouteBuilder MapForecastEndpoints(this IEndpointRouteBuilder app, string routeName = GetDemandForecastEndpoint.Name)
    {
        var group = app.MapGroup("/menu").WithTags("Forecast");

        GetDemandForecastEndpoint.Map(group, routeName);

        return app;
    }
}
