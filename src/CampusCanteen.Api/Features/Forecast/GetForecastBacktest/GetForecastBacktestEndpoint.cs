using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Forecast.GetForecastBacktest;

/// <summary><c>GET /api/v1/menu/forecast/backtest?weeks=6</c> (README §7, D73), Manager only.</summary>
public static class GetForecastBacktestEndpoint
{
    public const string Name = "GetForecastBacktest";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/forecast/backtest", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<Ok<GetForecastBacktestResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetForecastBacktestRequest request,
        IQueryHandler<GetForecastBacktestQuery, GetForecastBacktestResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
