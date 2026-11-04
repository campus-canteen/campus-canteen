using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

public sealed class EfOrderRepository(CampusCanteenDbContext context) : IOrderRepository
{
    public Task<bool> HasActiveOrderAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default) =>
        context.Orders.AnyAsync(
            order => order.StudentId == studentId &&
                     order.MenuDate == menuDate &&
                     order.Status != OrderStatus.Cancelled,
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
}
