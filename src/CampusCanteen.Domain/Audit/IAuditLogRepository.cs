namespace CampusCanteen.Domain.Audit;

/// <summary>The audit log's write side (R45): entries are only added, in the caller's unit of work, never changed.</summary>
public interface IAuditLogRepository
{
    Task AddAsync(AuditEntry entry, CancellationToken cancellationToken = default);
}
