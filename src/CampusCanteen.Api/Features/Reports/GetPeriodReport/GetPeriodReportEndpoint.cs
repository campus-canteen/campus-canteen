using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Reports.GetPeriodReport;

/// <summary><c>GET /api/v1/reports/period?from=&amp;to=</c>: manager's period report (README §7).</summary>
public static class GetPeriodReportEndpoint
{
    public const string Name = "GetPeriodReport";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/period", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<Ok<GetPeriodReportResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetPeriodReportRequest request,
        IQueryHandler<GetPeriodReportQuery, GetPeriodReportResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
