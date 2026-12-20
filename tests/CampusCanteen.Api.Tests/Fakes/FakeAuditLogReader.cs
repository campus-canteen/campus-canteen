using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IAuditLogReader"/> (R45): the rows it is given, filtered to the UTC range and ordered newest first,
/// as the reader promises; records <see cref="LastRange"/> and <see cref="LastPage"/>, <c>null</c> when never asked.
/// </summary>
public sealed class FakeAuditLogReader(params AuditRow[] rows) : IAuditLogReader
{
    public (DateTime FromUtc, DateTime ToUtc)? LastRange { get; private set; }

    public (int Skip, int Take)? LastPage { get; private set; }

    public Task<AuditLogPage> GetPageAsync(DateTime fromUtc, DateTime toUtc, int skip, int take, CancellationToken cancellationToken = default)
    {
        LastPage = (skip, take);
        var within = Within(fromUtc, toUtc);
        return Task.FromResult(new AuditLogPage([.. within.Skip(skip).Take(take)], within.Count));
    }

    public Task<IReadOnlyList<AuditRow>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AuditRow>>(Within(fromUtc, toUtc));

    private List<AuditRow> Within(DateTime fromUtc, DateTime toUtc)
    {
        LastRange = (fromUtc, toUtc);
        return [.. rows.Where(row => row.AtUtc >= fromUtc && row.AtUtc < toUtc).OrderByDescending(row => row.AtUtc).ThenByDescending(row => row.Id)];
    }
}
