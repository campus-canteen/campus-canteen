using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.MarkNoShow;

/// <summary>
/// UC-07: the counter marks an order a no-show once its pickup window has ended (R6). The student is told in the same
/// save (D70), with the charge a <c>Wallet</c> order keeps (D66).
/// </summary>
public sealed class MarkNoShowHandler(
    IOrderRepository orders,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<MarkNoShowCommand>
{
    public async Task<Result> HandleAsync(MarkNoShowCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var order = await orders.GetByIdAsync(command.Id, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        var now = clock.UtcNow;
        var marked = order.Value.MarkNoShow(now, clock.ToUtc(order.Value.MenuDate, order.Value.Pickup.End));
        if (marked.IsFailure)
        {
            return marked.Error;
        }

        var updated = await orders.UpdateAsync(order.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await notifications.AddAsync([NoShowNotice(order.Value, now)], cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>D70: what the student is told; a <c>Wallet</c> order keeps its whole charge (D66), one at the counter owes nothing.</summary>
    private static Notification NoShowNotice(Order order, DateTime now) => Notification.NoShowRecorded(
        order.StudentId, order.Id, order.MenuDate, order.Payment == OrderPayment.Wallet ? order.Total : null, now);
}
