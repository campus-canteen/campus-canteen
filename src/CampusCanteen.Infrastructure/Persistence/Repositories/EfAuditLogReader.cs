using CampusCanteen.Domain.Audit;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IAuditLogReader"/> over <c>AuditEntries</c> (R45): the period over the <c>AtUtc</c> index, newest first
/// (then by id), untracked. The actor's name and email, and the target's email, are scalar subqueries on
/// <c>Accounts</c> by id: <c>null</c> once the account is deleted, and for a dish or a menu, whose id is no account's.
/// A page is the count, then the rows: 2 round trips; the export 1.
/// </summary>
public sealed class EfAuditLogReader(CampusCanteenDbContext context) : IAuditLogReader
{
    public async Task<AuditLogPage> GetPageAsync(
        DateTime fromUtc, DateTime toUtc, int skip, int take, CancellationToken cancellationToken = default)
    {
        var entries = Within(fromUtc, toUtc);
        var total = await entries.CountAsync(cancellationToken);
        var rows = await Rows(entries).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return new AuditLogPage(rows, total);
    }

    public async Task<IReadOnlyList<AuditRow>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await Rows(Within(fromUtc, toUtc)).ToListAsync(cancellationToken);

    private IQueryable<AuditEntry> Within(DateTime fromUtc, DateTime toUtc) =>
        context.AuditEntries.AsNoTracking().Where(entry => entry.AtUtc >= fromUtc && entry.AtUtc < toUtc);

    private IQueryable<AuditRow> Rows(IQueryable<AuditEntry> entries) =>
        entries
            .OrderByDescending(entry => entry.AtUtc)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new AuditRow(
                entry.Id,
                entry.AtUtc,
                new AuditActor(
                    entry.ActorId,
                    context.Accounts.Where(account => account.Id == entry.ActorId).Select(account => account.Name).FirstOrDefault(),
                    context.Accounts.Where(account => account.Id == entry.ActorId).Select(account => account.Email).FirstOrDefault()),
                entry.Action,
                new AuditTarget(
                    entry.TargetId,
                    entry.TargetLabel,
                    context.Accounts.Where(account => account.Id == entry.TargetId).Select(account => account.Email).FirstOrDefault()),
                new AuditValues(entry.Amount, entry.PreviousAmount, entry.Role, entry.IsActive)));
}
