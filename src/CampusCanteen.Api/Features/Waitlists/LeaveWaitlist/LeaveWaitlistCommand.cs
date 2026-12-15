namespace CampusCanteen.Api.Features.Waitlists.LeaveWaitlist;

/// <summary>The signed-in student stops waiting for a dish of one day (D70).</summary>
public sealed record LeaveWaitlistCommand(Guid StudentId, DateOnly MenuDate, Guid MenuItemId);
