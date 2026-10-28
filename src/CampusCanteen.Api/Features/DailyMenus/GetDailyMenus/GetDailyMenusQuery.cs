namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

/// <summary>Inclusive date range; either bound may be <c>null</c>.</summary>
public sealed record GetDailyMenusQuery(DateOnly? From, DateOnly? To);
