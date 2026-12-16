namespace CampusCanteen.Api.Features.Waitlists.JoinWaitlist;

/// <summary>The signed-in student waits for a sold-out dish of one day (D70).</summary>
public sealed record JoinWaitlistCommand(Guid StudentId, DateOnly MenuDate, Guid MenuItemId);
