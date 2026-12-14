using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

public sealed class EfOrderRepository(CampusCanteenDbContext context) : IOrderRepository
{
    public async Task<Result<Order>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await context.Orders.Include(order => order.Lines).FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
        return order is null ? OrderErrors.NotFound(id) : order;
    }

    public Task<bool> HasActiveOrderAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default) =>
        context.Orders.AnyAsync(
            order => order.StudentId == studentId &&
                     order.MenuDate == menuDate &&
                     order.Status != OrderStatus.Cancelled,
            cancellationToken);

    public Task<bool> HasOrderToCollectAsync(Guid studentId, DateOnly today, CancellationToken cancellationToken = default) =>
        context.Orders.AnyAsync(
            order => order.StudentId == studentId && order.MenuDate >= today && order.Status == OrderStatus.Placed,
            cancellationToken);

    public async Task<Result<Order>> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (await context.Orders.AnyAsync(existing => existing.Id == order.Id, cancellationToken))
        {
            return OrderErrors.DuplicateId(order.Id);
        }

        context.Orders.Add(order);
        return order;
    }

    public async Task<Result<Order>> UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        var entry = context.Entry(order);
        if (entry.State == EntityState.Detached &&
            !await context.Orders.AnyAsync(existing => existing.Id == order.Id, cancellationToken))
        {
            return OrderErrors.NotFound(order.Id);
        }

        // An order whose lines changed but not its own columns (UpdateOrder, R20) is still saved under its Version, so
        // two changes of one order cannot both save (D14): the row is updated, and its token checked, every time.
        if (entry.State == EntityState.Unchanged)
        {
            entry.State = EntityState.Modified;
        }

        return order;
    }
}
