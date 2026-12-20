using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Audit.ExportAuditLog;

/// <summary>
/// The audit log as a CSV file (R45): every staff action of a period of canteen-local days, newest first, as route 67
/// shows it. The same period check; an empty period is a file with the header only. Only reads.
/// </summary>
public sealed class ExportAuditLogHandler(IAuditLogReader log, CanteenClock clock)
    : IQueryHandler<ExportAuditLogQuery, ExportAuditLogResponse>
{
    public async Task<Result<ExportAuditLogResponse>> HandleAsync(ExportAuditLogQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var period = AuditPeriod.Check(query.From, query.To, clock);
        if (period.IsFailure)
        {
            return period.Error;
        }

        var rows = await log.ListAsync(period.Value.FromUtc, period.Value.ToUtc, cancellationToken);
        return ExportAuditLogResponse.From(period.Value, rows);
    }
}
