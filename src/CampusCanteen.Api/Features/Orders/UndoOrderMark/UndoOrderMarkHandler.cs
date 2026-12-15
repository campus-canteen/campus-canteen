using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.UndoOrderMark;

public sealed class UndoOrderMarkHandler(
    IOrderRepository orders,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<UndoOrderMarkCommand>
{
    public async Task<Result> HandleAsync(UndoOrderMarkCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var order = await orders.GetByIdAsync(command.Id, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        var wasNoShow = order.Value.Status == OrderStatus.NoShow;
        var undone = order.Value.UndoMark(clock.Today);
        if (undone.IsFailure)
        {
            return undone.Error;
        }

        var updated = await orders.UpdateAsync(order.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        if (wasNoShow)
        {
            // D70: an undone no-show takes back what the student was told; an email already sent stays sent.
            await notifications.RemoveForOrderAsync(order.Value.Id, NotificationKind.NoShowRecorded, cancellationToken);
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
