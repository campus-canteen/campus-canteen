using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>In-memory <see cref="IAuditLogRepository"/> (R45): adds take effect at once; <see cref="Clear"/> for <c>OnReset</c>.</summary>
public sealed class FakeAuditLogRepository : IAuditLogRepository
{
    private readonly List<AuditEntry> _entries = [];

    public IReadOnlyList<AuditEntry> Entries => _entries;

    public Task AddAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        _entries.Add(entry);
        return Task.CompletedTask;
    }

    public void Clear() => _entries.Clear();
}
