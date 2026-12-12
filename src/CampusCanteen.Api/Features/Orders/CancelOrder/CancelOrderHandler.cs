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

        var order = await LoadOwnOrderAsync(command, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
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

        var released = ReleaseToMenu(menu.Value, order.Value);
        return released.IsFailure ? released : await SaveAsync(order.Value, cancellationToken);
    }

    /// <summary>
    /// D42: a student cancels only their own order. Another student's order answers as if it did not exist, so the answer
    /// does not tell anyone which order ids are real.
    /// </summary>
    private async Task<Result<Order>> LoadOwnOrderAsync(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(command.Id, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        return order.Value.StudentId == command.StudentId ? order.Value : OrderErrors.NotFound(command.Id);
    }

    /// <summary>R8: the portions and the slot place go back to the menu.</summary>
    private static Result ReleaseToMenu(DailyMenu menu, Order order)
    {
        foreach (var line in order.Lines)
        {
            var released = menu.ReleasePortions(line.MenuItemId, line.Quantity);
            if (released.IsFailure)
            {
                return released.Error;
            }
        }

        return menu.ReleaseSlot(order.Pickup.Start);
    }

    private async Task<Result> SaveAsync(Order order, CancellationToken cancellationToken)
    {
        var updated = await orders.UpdateAsync(order, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
