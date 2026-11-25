namespace CampusCanteen.Api.Features.Orders.GetDayOrders;

/// <summary>The menu date whose orders the counter reads; <c>default</c> when the request had none.</summary>
public sealed record GetDayOrdersQuery(DateOnly MenuDate);
