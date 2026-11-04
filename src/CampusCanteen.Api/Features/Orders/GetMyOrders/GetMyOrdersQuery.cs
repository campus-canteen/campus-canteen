namespace CampusCanteen.Api.Features.Orders.GetMyOrders;

/// <summary>Inclusive menu-date range (either bound may be <c>null</c>) and a 1-based page.</summary>
public sealed record GetMyOrdersQuery(Guid StudentId, DateOnly? From, DateOnly? To, int Page);
