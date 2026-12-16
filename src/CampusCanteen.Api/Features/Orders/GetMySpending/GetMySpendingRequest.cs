namespace CampusCanteen.Api.Features.Orders.GetMySpending;

/// <summary>
/// The inclusive canteen-local date range from the query string (<c>yyyy-MM-dd</c>), bound with <c>[AsParameters]</c>; the
/// student is the signed-in account (D42).
/// </summary>
public sealed record GetMySpendingRequest(DateOnly? From, DateOnly? To)
{
    public GetMySpendingQuery ToQuery(Guid studentId) => new(studentId, From, To);
}
