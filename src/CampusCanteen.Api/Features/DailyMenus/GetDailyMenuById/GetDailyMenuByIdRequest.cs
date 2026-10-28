namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

/// <summary>Bound from the route with <c>[AsParameters]</c>.</summary>
public sealed record GetDailyMenuByIdRequest(Guid Id)
{
    public GetDailyMenuByIdQuery ToQuery() => new(Id);
}
