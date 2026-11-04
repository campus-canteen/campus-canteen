namespace CampusCanteen.Api.Features.Orders.GetMyOrders;

/// <summary>The student from the route; the optional range and page from the query string, bound with <c>[AsParameters]</c>.</summary>
public sealed record GetMyOrdersRequest(Guid StudentId, DateOnly? From, DateOnly? To, int? Page)
{
    public GetMyOrdersQuery ToQuery() => new(StudentId, From, To, Page ?? 1);
}
