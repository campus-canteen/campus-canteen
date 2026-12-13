using CampusCanteen.Domain.Orders;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IStudentOrdersReader"/> as read-only projections: no aggregate is tracked or materialised, and the filter,
/// order and page all run in SQLite. Two round trips: the count, then the page with its lines.
/// </summary>
public sealed class EfStudentOrdersReader(CampusCanteenDbContext context) : IStudentOrdersReader
{
    public async Task<StudentOrdersPage> GetAsync(
        Guid studentId,
        DateOnly? from,
        DateOnly? to,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var matching = Matching(studentId, from, to);
        var total = await matching.CountAsync(cancellationToken);
        var rows = await AsRows(NewestFirst(matching).Skip(skip).Take(take)).ToListAsync(cancellationToken);

        return new StudentOrdersPage(rows, total);
    }

    /// <summary>The student's orders whose menu date is in the range, either bound optional.</summary>
    private IQueryable<Order> Matching(Guid studentId, DateOnly? from, DateOnly? to)
    {
        var matching = context.Orders.AsNoTracking().Where(order => order.StudentId == studentId);
        if (from is { } first)
        {
            matching = matching.Where(order => order.MenuDate >= first);
        }

        return to is { } last ? matching.Where(order => order.MenuDate <= last) : matching;
    }

    /// <summary>Newest menu date first, then the most recently placed; the id makes the order total, so pages never overlap.</summary>
    private static IQueryable<Order> NewestFirst(IQueryable<Order> orders) =>
        orders
            .OrderByDescending(order => order.MenuDate)
            .ThenByDescending(order => order.PlacedAtUtc)
            .ThenByDescending(order => order.Id);

    /// <summary>Each order with its lines: the dish's name and the student's rating of it (R31), <c>null</c> for none.</summary>
    private IQueryable<StudentOrderRow> AsRows(IQueryable<Order> orders) =>
        orders.Select(order => new StudentOrderRow(
            order.Id,
            order.MenuDate,
            order.Pickup.Start,
            order.Pickup.End,
            order.Status,
            order.PlacedAtUtc,
            order.Lines
                .OrderBy(line => line.Id)
                .Select(line => new StudentOrderLineRow(
                    line.MenuItemId,
                    context.MenuItems.Where(item => item.Id == line.MenuItemId).Select(item => item.Name).FirstOrDefault(),
                    line.Quantity,
                    // The line's own OrderId (a shadow key), not order.Id: a reference to the outer order here needs
                    // SQL APPLY, which SQLite does not have.
                    context.DishRatings
                        .Where(rating => rating.OrderId == EF.Property<Guid>(line, "OrderId") && rating.MenuItemId == line.MenuItemId)
                        .Select(rating => (bool?)rating.Liked)
                        .FirstOrDefault(),
                    line.UnitPrice))
                .ToList(),
            order.Payment));
}
