using CampusCanteen.Api.Features.Forecast.GetDemandForecast;
using CampusCanteen.Api.Features.Forecast.GetForecastAccuracy;
using CampusCanteen.Api.Features.Forecast.GetForecastBacktest;
using CampusCanteen.Api.Features.Forecast.GetForecastLog;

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

    /// <summary>
    /// The forecast log under <c>/forecast</c> in the version group only (<c>/api/v1/forecast/logs</c>): the brief's
    /// <c>/api</c> alias is for the forecast itself.
    /// </summary>
    public static IEndpointRouteBuilder MapForecastLogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/forecast").WithTags("Forecast");

        GetForecastLogEndpoint.Map(group);

        return app;
    }

    /// <summary>The manager-only accuracy and backtest routes (D52, D73) are mapped on <c>/api/v1</c>, never the brief's alias.</summary>
    public static IEndpointRouteBuilder MapForecastAccuracyEndpoint(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/menu").WithTags("Forecast");

        GetForecastAccuracyEndpoint.Map(group);
        GetForecastBacktestEndpoint.Map(group);

        return app;
    }
}
