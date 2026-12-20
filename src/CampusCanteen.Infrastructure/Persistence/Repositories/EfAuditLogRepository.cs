using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

public sealed class EfAuditLogRepository(CampusCanteenDbContext context) : IAuditLogRepository
{
    public Task AddAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // The id is new (D21): nothing can clash. Saved with the action, in the caller's one save.
        context.AuditEntries.Add(entry);
        return Task.CompletedTask;
    }
}
