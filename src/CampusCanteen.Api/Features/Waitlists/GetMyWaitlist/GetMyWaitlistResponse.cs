namespace CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;

/// <summary>The dishes the student waits for on the day, in the order joined; none is an empty list (D70).</summary>
public sealed record GetMyWaitlistResponse(DateOnly MenuDate, IReadOnlyList<Guid> MenuItemIds);
