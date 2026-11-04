using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.MarkPickedUp;

public sealed class MarkPickedUpHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<MarkPickedUpCommand>
{
    public async Task<Result> HandleAsync(MarkPickedUpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var order = await orders.GetByIdAsync(command.Id, cancellationToken);
        if (order.IsFailure)
        {
            return order.Error;
        }

        var pickedUp = order.Value.MarkPickedUp(clock.Today);
        if (pickedUp.IsFailure)
        {
            return pickedUp.Error;
        }

        var updated = await orders.UpdateAsync(order.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
