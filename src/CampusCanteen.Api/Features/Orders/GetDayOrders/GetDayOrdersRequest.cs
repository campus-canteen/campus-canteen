namespace CampusCanteen.Api.Features.Orders.GetDayOrders;

/// <summary>The <c>date</c> from the query string, bound with <c>[AsParameters]</c>; a missing one reaches the handler as <c>default</c>.</summary>
public sealed record GetDayOrdersRequest(DateOnly? Date)
{
    public GetDayOrdersQuery ToQuery() => new(Date ?? default);
}
