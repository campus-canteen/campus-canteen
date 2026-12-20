using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Audit.ExportAuditLog;

/// <summary>
/// <c>GET /api/v1/audit/export?from=&amp;to=</c> (route 68): the audit log as a CSV download
/// (<c>Content-Disposition: attachment</c>), for the administrator only (R16, R45).
/// </summary>
public static class ExportAuditLogEndpoint
{
    public const string Name = "ExportAuditLog";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/export", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> HandleAsync(
        [AsParameters] ExportAuditLogRequest request,
        IQueryHandler<ExportAuditLogQuery, ExportAuditLogResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess
            ? TypedResults.File(result.Value.ToBytes(), Csv.ContentType, result.Value.FileName)
            : result.Error.ToProblem();
    }
}
