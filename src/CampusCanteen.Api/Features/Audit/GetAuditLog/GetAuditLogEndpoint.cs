using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Audit.GetAuditLog;

/// <summary><c>GET /api/v1/audit?from=&amp;to=&amp;page=</c> (route 67): the audit log, for the administrator only (R16, R45).</summary>
public static class GetAuditLogEndpoint
{
    public const string Name = "GetAuditLog";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<Ok<GetAuditLogResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetAuditLogRequest request,
        IQueryHandler<GetAuditLogQuery, GetAuditLogResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
