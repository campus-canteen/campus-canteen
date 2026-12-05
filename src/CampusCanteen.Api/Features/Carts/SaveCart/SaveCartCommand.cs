using CampusCanteen.Domain.Carts;

namespace CampusCanteen.Api.Features.Carts.SaveCart;

public sealed record SaveCartCommand(
    Guid StudentId,
    DateOnly MenuDate,
    TimeOnly? PickupStart,
    IReadOnlyList<CartLine> Lines);
