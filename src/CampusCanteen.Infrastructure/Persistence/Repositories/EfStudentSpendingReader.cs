using CampusCanteen.Domain.Orders;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IStudentSpendingReader"/> as read-only projections, summed in SQLite (decimals through EF Core's own SQLite
/// functions): the lines of the student's counted orders (R38), summed once per order and once per dish. The months and
/// the top dishes are built from those rows: two round trips, one for a student who paid nothing in the period. No
/// aggregate is tracked or materialised, and there is no loop over the months.
/// </summary>
public sealed class EfStudentSpendingReader(CampusCanteenDbContext context) : IStudentSpendingReader
{
    public async Task<StudentSpending> GetAsync(
        Guid studentId,
        DateOnly from,
        DateOnly to,
        int topDishes,
        CancellationToken cancellationToken = default)
    {
        var orders = await PaidOrders(studentId, from, to).ToListAsync(cancellationToken);
        if (orders.Count == 0)
        {
            return StudentSpending.None;
        }

        var dishes = await PaidDishes(studentId, from, to).ToListAsync(cancellationToken);

        return new StudentSpending(Months(orders), Top(dishes, topDishes));
    }

    /// <summary>
    /// R38: the lines of the student's orders whose money has left their hands, by menu date: a <c>Wallet</c> order not
    /// cancelled (charged when placed, a no-show's charge kept), or an <c>AtCounter</c> order picked up. A line's amount is
    /// its unit price × quantity, what the order's total is made of.
    /// </summary>
    private IQueryable<PaidLine> PaidLines(Guid studentId, DateOnly from, DateOnly to) =>
        context.Orders
            .AsNoTracking()
            .Where(order => order.StudentId == studentId && order.MenuDate >= from && order.MenuDate <= to)
            .Where(order => (order.Payment == OrderPayment.Wallet && order.Status != OrderStatus.Cancelled)
                || (order.Payment == OrderPayment.AtCounter && order.Status == OrderStatus.PickedUp))
            .SelectMany(order => order.Lines, (order, line) => new PaidLine
            {
                OrderId = order.Id,
                MenuDate = order.MenuDate,
                Payment = order.Payment,
                MenuItemId = line.MenuItemId,
                Quantity = line.Quantity,
                Amount = line.UnitPrice * line.Quantity,
            });

    /// <summary>One row per counted order: its menu date, how it was paid and its lines' total. At most one a day (R11).</summary>
    private IQueryable<PaidOrder> PaidOrders(Guid studentId, DateOnly from, DateOnly to) =>
        PaidLines(studentId, from, to)
            .GroupBy(line => new { line.OrderId, line.MenuDate, line.Payment })
            .Select(order => new PaidOrder
            {
                MenuDate = order.Key.MenuDate,
                Payment = order.Key.Payment,
                Amount = order.Sum(line => line.Amount),
            });

    /// <summary>One row per dish of the counted orders: its portions, their money and its name, <c>null</c> when it no longer exists.</summary>
    private IQueryable<PaidDish> PaidDishes(Guid studentId, DateOnly from, DateOnly to) =>
        PaidLines(studentId, from, to)
            .GroupBy(line => line.MenuItemId)
            .Select(dish => new PaidDish
            {
                MenuItemId = dish.Key,
                Name = context.MenuItems.Where(item => item.Id == dish.Key).Select(item => item.Name).FirstOrDefault(),
                Portions = dish.Sum(line => line.Quantity),
                Amount = dish.Sum(line => line.Amount),
            });

    /// <summary>One row per calendar month with a counted order, oldest first: each order in the month of its menu date.</summary>
    private static List<SpendingMonthRow> Months(List<PaidOrder> orders) =>
        orders
            .GroupBy(order => (order.MenuDate.Year, order.MenuDate.Month))
            .OrderBy(month => month.Key.Year)
            .ThenBy(month => month.Key.Month)
            .Select(month => new SpendingMonthRow(
                month.Key.Year,
                month.Key.Month,
                month.Where(order => order.Payment == OrderPayment.Wallet).Sum(order => order.Amount),
                month.Where(order => order.Payment == OrderPayment.AtCounter).Sum(order => order.Amount),
                month.Count()))
            .ToList();

    /// <summary>
    /// The dishes with the most money paid: by amount (highest first), then portions (most first), then name (ignoring
    /// case, a dish with no name last), then dish id, so equal dishes always come in the same order.
    /// </summary>
    private static List<SpendingDishRow> Top(List<PaidDish> dishes, int take) =>
        dishes
            .OrderByDescending(dish => dish.Amount)
            .ThenByDescending(dish => dish.Portions)
            .ThenBy(dish => dish.Name is null)
            .ThenBy(dish => dish.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(dish => dish.MenuItemId)
            .Take(take)
            .Select(dish => new SpendingDishRow(dish.MenuItemId, dish.Name, dish.Portions, dish.Amount))
            .ToList();

    private sealed class PaidLine
    {
        public Guid OrderId { get; init; }

        public DateOnly MenuDate { get; init; }

        public OrderPayment Payment { get; init; }

        public Guid MenuItemId { get; init; }

        public int Quantity { get; init; }

        public decimal Amount { get; init; }
    }

    private sealed class PaidOrder
    {
        public DateOnly MenuDate { get; init; }

        public OrderPayment Payment { get; init; }

        public decimal Amount { get; init; }
    }

    private sealed class PaidDish
    {
        public Guid MenuItemId { get; init; }

        public string? Name { get; init; }

        public int Portions { get; init; }

        public decimal Amount { get; init; }
    }
}
