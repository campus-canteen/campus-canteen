using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Forecast.GetForecastLog;

/// <summary>
/// <c>GET /api/v1/forecast/logs?from=&amp;to=</c> (README §7, §10.8): the forecast log as a CSV download
/// (<c>Content-Disposition: attachment</c>), for the administrator only (R16).
/// </summary>
public static class GetForecastLogEndpoint
{
    public const string Name = "GetForecastLog";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/logs", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetForecastLogRequest request,
        IQueryHandler<GetForecastLogQuery, GetForecastLogResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess
            ? TypedResults.File(result.Value.ToBytes(), Csv.ContentType, result.Value.FileName)
            : result.Error.ToProblem();
    }
}
