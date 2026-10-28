namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

/// <summary>Optional inclusive date range from the query string, bound with <c>[AsParameters]</c>.</summary>
public sealed record GetDailyMenusRequest(DateOnly? From, DateOnly? To)
{
    public GetDailyMenusQuery ToQuery() => new(From, To);
}
