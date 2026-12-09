using CampusCanteen.Domain.Orders;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IStudentOrdersReader"/> as one read-only projection: no aggregate is tracked or materialised, and the
/// filter, order and page all run in SQLite.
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
        var matching = context.Orders.AsNoTracking().Where(order => order.StudentId == studentId);
        if (from is { } first)
        {
            matching = matching.Where(order => order.MenuDate >= first);
        }

        if (to is { } last)
        {
            matching = matching.Where(order => order.MenuDate <= last);
        }

        var total = await matching.CountAsync(cancellationToken);

        // Newest menu date first, then the most recently placed; the id makes the order total, so pages never overlap.
        var rows = await matching
            .OrderByDescending(order => order.MenuDate)
            .ThenByDescending(order => order.PlacedAtUtc)
            .ThenByDescending(order => order.Id)
            .Skip(skip)
            .Take(take)
            .Select(order => new StudentOrderRow(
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
                            .FirstOrDefault()))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return new StudentOrdersPage(rows, total);
    }
}
