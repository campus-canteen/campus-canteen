using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="ITakingsReader"/> as read-only projections, summed in SQLite (decimals through EF Core's own SQLite
/// functions): the wallet entries of the period's orders per menu date, order status and kind, and the picked-up
/// <c>AtCounter</c> lines per menu date. The days are built from those rows: two round trips, no aggregate tracked or
/// materialised, no loop over the days. Top-ups and payouts belong to no order, so they never count.
/// </summary>
public sealed class EfTakingsReader(CampusCanteenDbContext context) : ITakingsReader
{
    public async Task<IReadOnlyList<DayTakings>> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var wallet = await WalletMoney(from, to).ToListAsync(cancellationToken);
        var counter = await CounterMoney(from, to).ToDictionaryAsync(row => row.MenuDate, row => row.Amount, cancellationToken);

        return wallet.Select(row => row.MenuDate)
            .Concat(counter.Keys)
            .Distinct()
            .Order()
            .Select(date => Day(date, wallet.Where(row => row.MenuDate == date).ToList(), counter.GetValueOrDefault(date)))
            .ToList();
    }

    /// <summary>The order entries of the period's orders, summed per menu date, the order's status and the entry's kind.</summary>
    private IQueryable<WalletMoneyRow> WalletMoney(DateOnly from, DateOnly to) =>
        context.Wallets
            .AsNoTracking()
            .SelectMany(wallet => wallet.Entries)
            .Join(context.Orders, entry => entry.OrderId, order => order.Id, (entry, order) => new { order.MenuDate, order.Status, entry.Kind, entry.Amount })
            .Where(row => row.MenuDate >= from && row.MenuDate <= to)
            .GroupBy(row => new { row.MenuDate, row.Status, row.Kind })
            .Select(group => new WalletMoneyRow
            {
                MenuDate = group.Key.MenuDate,
                Status = group.Key.Status,
                Kind = group.Key.Kind,
                Amount = group.Sum(row => row.Amount),
            });

    /// <summary>D66: an <c>AtCounter</c> order is paid in cash when it is picked up; its lines' totals per menu date.</summary>
    private IQueryable<CounterMoneyRow> CounterMoney(DateOnly from, DateOnly to) =>
        context.Orders
            .AsNoTracking()
            .Where(order => order.Payment == OrderPayment.AtCounter && order.Status == OrderStatus.PickedUp)
            .Where(order => order.MenuDate >= from && order.MenuDate <= to)
            .SelectMany(order => order.Lines, (order, line) => new { order.MenuDate, Amount = line.UnitPrice * line.Quantity })
            .GroupBy(row => row.MenuDate)
            .Select(day => new CounterMoneyRow { MenuDate = day.Key, Amount = day.Sum(row => row.Amount) });

    /// <summary>
    /// One day's takings: wallet money still held by orders not cancelled (charges are negative, refunds positive, so it is
    /// minus their sum), every refund, and the part held by no-shows.
    /// </summary>
    private static DayTakings Day(DateOnly date, List<WalletMoneyRow> wallet, decimal counter) =>
        new(
            date,
            -wallet.Where(row => row.Status != OrderStatus.Cancelled).Sum(row => row.Amount),
            counter,
            wallet.Where(row => row.Kind == WalletEntryKind.Refund).Sum(row => row.Amount),
            -wallet.Where(row => row.Status == OrderStatus.NoShow).Sum(row => row.Amount));

    private sealed class WalletMoneyRow
    {
        public DateOnly MenuDate { get; init; }

        public OrderStatus Status { get; init; }

        public WalletEntryKind Kind { get; init; }

        public decimal Amount { get; init; }
    }

    private sealed class CounterMoneyRow
    {
        public DateOnly MenuDate { get; init; }

        public decimal Amount { get; init; }
    }
}
