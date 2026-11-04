using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.CancelOrder;

public sealed class CancelOrderHandler(
    IOrderRepository orders,
    IDailyMenuRepository dailyMenus,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    TimeProvider timeProvider) : ICommandHandler<CancelOrderCommand>
{
    public async Task<Result> HandleAsync(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var order = await orders.GetByIdAsync(command.Id, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        var menu = await dailyMenus.GetByDateAsync(order.Value.MenuDate, cancellationToken);
        if (menu.IsFailure)
        {
            return menu.Error;
        }

        var cancelled = order.Value.Cancel(
            timeProvider.GetUtcNow().UtcDateTime,
            clock.CutoffUtc(order.Value.MenuDate));
        if (cancelled.IsFailure)
        {
            return cancelled.Error;
        }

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
