namespace CampusCanteen.Api.Features.Orders.GetMyOrders;

/// <summary>The optional range and page from the query string, bound with <c>[AsParameters]</c>; the student is the signed-in account (D42).</summary>
public sealed record GetMyOrdersRequest(DateOnly? From, DateOnly? To, int? Page)
{
    public GetMyOrdersQuery ToQuery(Guid studentId) => new(studentId, From, To, Page ?? 1);
}
