using CampusCanteen.Domain.Ratings;

namespace CampusCanteen.Api.Features.Orders.RateOrderDishes;

/// <summary>The body of route 42: the dishes rated (R31); the order comes from the route, the student from the cookie (D42).</summary>
public sealed record RateOrderDishesRequest(IReadOnlyList<RateOrderDishRequest>? Ratings)
{
    public RateOrderDishesCommand ToCommand(Guid orderId, Guid studentId) =>
        new(orderId, studentId, (Ratings ?? []).Select(rating => new NewDishRating(rating.MenuItemId, rating.Liked)).ToArray());
}

/// <summary>
/// One dish's rating. A value type on purpose, as <c>SaveCartLineRequest</c>: a <c>null</c> element in <c>ratings</c> then
/// fails JSON binding (400) instead of reaching <see cref="RateOrderDishesRequest.ToCommand"/> as a null reference (500).
/// <see cref="Liked"/> is nullable so that a missing value is refused, never read as thumbs down.
/// </summary>
public readonly record struct RateOrderDishRequest(Guid MenuItemId, bool? Liked);
