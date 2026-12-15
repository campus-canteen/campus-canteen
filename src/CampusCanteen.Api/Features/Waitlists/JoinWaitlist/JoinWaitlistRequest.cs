namespace CampusCanteen.Api.Features.Waitlists.JoinWaitlist;

/// <summary>The body: the day and the dish; a missing one reaches the handler as <c>default</c>. The student is the signed-in account (D42).</summary>
public sealed record JoinWaitlistRequest(DateOnly? MenuDate, Guid? MenuItemId)
{
    public JoinWaitlistCommand ToCommand(Guid studentId) => new(studentId, MenuDate ?? default, MenuItemId ?? Guid.Empty);
}
