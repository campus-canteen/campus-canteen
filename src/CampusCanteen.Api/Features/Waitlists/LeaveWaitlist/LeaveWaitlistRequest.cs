namespace CampusCanteen.Api.Features.Waitlists.LeaveWaitlist;

/// <summary>The <c>date</c> and <c>menuItemId</c> from the query string, bound with <c>[AsParameters]</c>; the student is the signed-in account (D42).</summary>
public sealed record LeaveWaitlistRequest(DateOnly? Date, Guid? MenuItemId)
{
    public LeaveWaitlistCommand ToCommand(Guid studentId) => new(studentId, Date ?? default, MenuItemId ?? Guid.Empty);
}
