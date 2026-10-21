namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed record GetDailyMenusRequest(DateOnly? From, DateOnly? To);
