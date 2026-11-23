namespace CampusCanteen.Api.Features.Orders.CancelOrder;

/// <summary>Cancels order <paramref name="Id"/> for <paramref name="StudentId"/>, the signed-in student (D42).</summary>
public sealed record CancelOrderCommand(Guid Id, Guid StudentId);
