using CampusCanteen.Domain.Ratings;

namespace CampusCanteen.Api.Features.Orders.RateOrderDishes;

public sealed record RateOrderDishesCommand(Guid OrderId, Guid StudentId, IReadOnlyList<NewDishRating> Ratings);
