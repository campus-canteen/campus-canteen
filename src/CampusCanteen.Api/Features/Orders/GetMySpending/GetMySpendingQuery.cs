namespace CampusCanteen.Api.Features.Orders.GetMySpending;

/// <summary>The signed-in student and the inclusive canteen-local period of menu dates; a date is <c>null</c> when its query parameter was omitted.</summary>
public sealed record GetMySpendingQuery(Guid StudentId, DateOnly? From, DateOnly? To);
