using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.CancelOrder;

/// <summary>UC-05: the signed-in student cancels their own order before the cutoff (R2); the portions and the slot place go back (R8).</summary>
public sealed class CancelOrderHandler(
    IOrderRepository orders,
    IDailyMenuRepository dailyMenus,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<CancelOrderCommand>
{
    public async Task<Result> HandleAsync(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var order = await orders.GetByIdAsync(command.Id, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        // D42: a student cancels only their own order. Another student's order answers as if it did not exist, so the
        // answer does not tell anyone which order ids are real.
        if (order.Value.StudentId != command.StudentId)
        {
            return OrderErrors.NotFound(command.Id);
        }

        var menu = await dailyMenus.GetByDateAsync(order.Value.MenuDate, cancellationToken);
        if (menu.IsFailure)
        {
            return menu.Error;
        }

        var cancelled = order.Value.Cancel(clock.UtcNow, clock.CutoffUtc(order.Value.MenuDate));
        if (cancelled.IsFailure)
        {
            return cancelled.Error;
        }

        // R8: the portions and the slot place go back to the menu.
        foreach (var line in order.Value.Lines)
        {
            var released = menu.Value.ReleasePortions(line.MenuItemId, line.Quantity);
            if (released.IsFailure)
            {
                return released.Error;
            }
        }

        var releasedSlot = menu.Value.ReleaseSlot(order.Value.Pickup.Start);
        if (releasedSlot.IsFailure)
        {
            return releasedSlot.Error;
        }

        var updated = await orders.UpdateAsync(order.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
