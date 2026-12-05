namespace CampusCanteen.Api.Features.Carts.GetCart;

public sealed record GetCartQuery(Guid StudentId, DateOnly MenuDate);
