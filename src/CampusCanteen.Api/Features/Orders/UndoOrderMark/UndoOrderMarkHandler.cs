using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.UndoOrderMark;

public sealed class UndoOrderMarkHandler(
    IOrderRepository orders,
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

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
