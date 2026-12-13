using CampusCanteen.Domain.Orders;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IDayOrdersReader"/> as one read-only projection: no aggregate is tracked or materialised, and the filter
/// and order run in SQLite. The student's and the dishes' names come from correlated subqueries, as in
/// <see cref="EfStudentOrdersReader"/>.
/// </summary>
public sealed class EfDayOrdersReader(CampusCanteenDbContext context) : IDayOrdersReader
{
    public async Task<IReadOnlyList<DayOrderRow>> GetAsync(DateOnly menuDate, CancellationToken cancellationToken = default)
    {
        // By pickup start, then the student's name; the id makes the order total, so two refreshes list alike.
        return await context.Orders
            .AsNoTracking()
            .Where(order => order.MenuDate == menuDate && order.Status != OrderStatus.Cancelled)
            .Select(order => new
            {
                Order = order,
                StudentName = context.Accounts
                    .Where(account => account.Id == order.StudentId)
                    .Select(account => account.Name)
                    .FirstOrDefault(),
            })
            .OrderBy(row => row.Order.Pickup.Start)
            .ThenBy(row => row.StudentName)
            .ThenBy(row => row.Order.Id)
            .Select(row => new DayOrderRow(
                row.Order.Id,
                row.StudentName,
                row.Order.Pickup.Start,
                row.Order.Pickup.End,
                row.Order.Status,
                row.Order.Lines
                    .OrderBy(line => line.Id)
                    .Select(line => new DayOrderLine(
                        line.MenuItemId,
                        context.MenuItems.Where(item => item.Id == line.MenuItemId).Select(item => item.Name).FirstOrDefault(),
                        line.Quantity,
                        line.UnitPrice))
                    .ToList(),
                row.Order.Payment))
            .ToListAsync(cancellationToken);
    }
}
