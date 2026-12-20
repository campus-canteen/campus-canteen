using CampusCanteen.Api.Features.Audit.ExportAuditLog;
using CampusCanteen.Api.Features.Audit.GetAuditLog;

namespace CampusCanteen.Api.Features.Audit;

public static class AuditEndpoints
{
    /// <summary>The audit log of staff actions (R45, D78): <c>/audit</c>, the administrator's only.</summary>
    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/audit").WithTags("Audit");
        GetAuditLogEndpoint.Map(group);
        ExportAuditLogEndpoint.Map(group);
        return app;
    }
}
