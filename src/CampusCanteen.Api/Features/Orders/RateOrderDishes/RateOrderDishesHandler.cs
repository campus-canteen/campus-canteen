using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Ratings;

namespace CampusCanteen.Api.Features.Orders.RateOrderDishes;

/// <summary>
/// UC-31: the signed-in student rates dishes of their own picked-up order, thumbs up or down (R31, D65). The request's
/// shape first (400), then the order: another student's or an unknown one is not found (404), then the domain's rule
/// (not picked up 409, after the days 422, a dish not on it 400). A dish rated before gets its rating changed; the order
/// itself never changes. Two first ratings of one dish at once clash on the (order, dish) index; the loser runs once
/// more and changes the winner's rating, so the last rating wins.
/// </summary>
public sealed class RateOrderDishesHandler(
    IOrderRepository orders,
    IDishRatingRepository ratings,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<RateOrderDishesCommand>
{
    public async Task<Result> HandleAsync(RateOrderDishesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = DishRating.CanRate(command.Ratings);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var result = await TryRateAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        // A racing first rating of the same dish got there first: forget what is tracked and run once more on fresh rows.
        unitOfWork.Reset();
        return await TryRateAsync(command, cancellationToken);
    }

    private async Task<Result> TryRateAsync(RateOrderDishesCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(command.OrderId, cancellationToken);
        if (order.IsFailure || order.Value.StudentId != command.StudentId)
        {
            // R16: another student's order is not found, never forbidden.
            return OrderErrors.NotFound(command.OrderId);
        }

        var existing = await ratings.GetForOrderAsync(order.Value.Id, cancellationToken);

        // Today decides R31's days, the instant only stamps the rating: no rule compares the two.
        var rated = DishRating.Rate(order.Value, existing, command.Ratings, clock.Today, clock.UtcNow);
        if (rated.IsFailure)
        {
            return rated.Error;
        }

        await ratings.AddAsync(rated.Value, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
