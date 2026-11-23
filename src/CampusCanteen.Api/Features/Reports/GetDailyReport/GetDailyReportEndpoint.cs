using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

/// <summary><c>GET /api/v1/reports/daily?date=</c>: UC-09 (README §7).</summary>
public static class GetDailyReportEndpoint
{
    public const string Name = "GetDailyReport";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/daily", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<Ok<GetDailyReportResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetDailyReportRequest request,
        IQueryHandler<GetDailyReportQuery, GetDailyReportResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
