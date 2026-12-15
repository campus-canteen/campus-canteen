namespace CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;

/// <summary>The signed-in student and a menu date.</summary>
public sealed record GetMyWaitlistQuery(Guid StudentId, DateOnly MenuDate);
