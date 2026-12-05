namespace CampusCanteen.Api.Features.Carts.GetCart;

/// <summary>
/// The <c>date</c> from the query string, bound with <c>[AsParameters]</c>; a missing one reaches the handler as
/// <c>default</c>. The student is the signed-in account (D42), never a value the client sends.
/// </summary>
public sealed record GetCartRequest(DateOnly? Date)
{
    public GetCartQuery ToQuery(Guid studentId) => new(studentId, Date ?? default);
}
