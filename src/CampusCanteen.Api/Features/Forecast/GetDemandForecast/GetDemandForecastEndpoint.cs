using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Forecast.GetDemandForecast;

/// <summary>
/// <c>GET /api/v1/menu/forecast?days=5</c> and the brief's own route, <c>GET /api/menu/forecast?days=5</c> (README §7,
/// D17): the same endpoint method on both groups, each with its own route name.
/// </summary>
public static class GetDemandForecastEndpoint
{
    public const string Name = "GetDemandForecast";

    public const string BriefRouteName = "GetDemandForecastBriefRoute";

    public static void Map(RouteGroupBuilder group, string name) =>
        group.MapGet("/forecast", HandleAsync).WithName(name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<Ok<GetDemandForecastResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetDemandForecastRequest request,
        IQueryHandler<GetDemandForecastQuery, GetDemandForecastResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
