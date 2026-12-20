using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.ExportAuditLog;
using CampusCanteen.Api.Features.Audit.GetAuditLog;
using CampusCanteen.Api.Features.Audit.Shared;

namespace CampusCanteen.Api.Features.Audit;

public static class AuditHandlers
{
    public static IServiceCollection AddAuditHandlers(this IServiceCollection services)
    {
        services.AddScoped<AuditTrail>();
        services.AddScoped<IQueryHandler<GetAuditLogQuery, GetAuditLogResponse>, GetAuditLogHandler>();
        services.AddScoped<IQueryHandler<ExportAuditLogQuery, ExportAuditLogResponse>, ExportAuditLogHandler>();
        return services;
    }
}
