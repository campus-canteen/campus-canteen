using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.MarkNoShow;

public sealed class MarkNoShowHandler(
    IOrderRepository orders,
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

        var marked = order.Value.MarkNoShow(
            clock.UtcNow,
            clock.ToUtc(order.Value.MenuDate, order.Value.Pickup.End));
        if (marked.IsFailure)
        {
            return marked.Error;
        }

        var updated = await orders.UpdateAsync(order.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
