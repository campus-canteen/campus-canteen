using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Forecast.GetForecastAccuracy;

/// <summary><c>GET /api/v1/menu/forecast/accuracy?days=10</c> (README §7, D52), Manager only.</summary>
public static class GetForecastAccuracyEndpoint
{
    public const string Name = "GetForecastAccuracy";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/forecast/accuracy", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<Ok<GetForecastAccuracyResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetForecastAccuracyRequest request,
        IQueryHandler<GetForecastAccuracyQuery, GetForecastAccuracyResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
