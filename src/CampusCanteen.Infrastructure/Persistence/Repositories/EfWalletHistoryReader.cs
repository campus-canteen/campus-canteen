using CampusCanteen.Domain.Wallets;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IWalletHistoryReader"/> as read-only projections over the student's ledger: no wallet is tracked or
/// materialised, and the sum, order and page all run in SQLite (the decimal sum through EF Core's own SQLite function).
/// Three round trips: the balance, the count, then the page.
/// </summary>
public sealed class EfWalletHistoryReader(CampusCanteenDbContext context) : IWalletHistoryReader
{
    public async Task<WalletHistoryPage> GetAsync(Guid studentId, int skip, int take, CancellationToken cancellationToken = default)
    {
        var entries = EntriesOf(studentId);
        var balance = await entries.SumAsync(entry => entry.Amount, cancellationToken);
        var total = await entries.CountAsync(cancellationToken);
        var rows = await AsRows(NewestFirst(entries).Skip(skip).Take(take)).ToListAsync(cancellationToken);

        return new WalletHistoryPage(balance, rows, total);
    }

    /// <summary>Every entry of the student's wallet; none when the student has no wallet.</summary>
    private IQueryable<WalletEntry> EntriesOf(Guid studentId) =>
        context.Wallets
            .AsNoTracking()
            .Where(wallet => wallet.StudentId == studentId)
            .SelectMany(wallet => wallet.Entries);

    /// <summary>Newest first; the id (a version 7, time-ordered) makes the order total, so pages never overlap.</summary>
    private static IQueryable<WalletEntry> NewestFirst(IQueryable<WalletEntry> entries) =>
        entries
            .OrderByDescending(entry => entry.CreatedAtUtc)
            .ThenByDescending(entry => entry.Id);

    /// <summary>Each entry with the menu date of its order, through a correlated subquery on the entry's own row.</summary>
    private IQueryable<WalletHistoryRow> AsRows(IQueryable<WalletEntry> entries) =>
        entries.Select(entry => new WalletHistoryRow(
            entry.Id,
            entry.Kind,
            entry.Amount,
            entry.CreatedAtUtc,
            entry.OrderId,
            context.Orders.Where(order => order.Id == entry.OrderId).Select(order => (DateOnly?)order.MenuDate).FirstOrDefault(),
            entry.Kind == WalletEntryKind.TopUp && entry.ByAccountId == null));
}
