namespace CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;

/// <summary>The <c>date</c> from the query string, bound with <c>[AsParameters]</c>; the student is the signed-in account (D42).</summary>
public sealed record GetMyWaitlistRequest(DateOnly? Date)
{
    public GetMyWaitlistQuery ToQuery(Guid studentId) => new(studentId, Date ?? default);
}
