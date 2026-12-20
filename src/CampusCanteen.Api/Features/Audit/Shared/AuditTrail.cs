using CampusCanteen.Api.Common;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Features.Audit.Shared;

/// <summary>
/// R45, D78: how a staff action is written to the audit log. A handler that changes a dish, a menu, a staff or student
/// account or a wallet records its entry after its change and before its one save, so a refused or lost change leaves no
/// entry and a saved one always has its entry. The instant is the clock's now.
/// </summary>
public sealed class AuditTrail(IAuditLogRepository log, CanteenClock clock)
{
    public Task RecordAsync(NewAuditEntry entry, CancellationToken cancellationToken) =>
        log.AddAsync(AuditEntry.Record(entry, clock.UtcNow), cancellationToken);
}
