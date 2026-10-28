namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;

/// <summary>Bound from the route with <c>[AsParameters]</c>; the date is <c>yyyy-MM-dd</c>.</summary>
public sealed record GetDailyMenuRequest(DateOnly Date)
{
    public GetDailyMenuQuery ToQuery() => new(Date);
}
