namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

/// <summary>Bound from the route with <c>[AsParameters]</c>. A successful delete has no body (204).</summary>
public sealed record DeleteDailyMenuRequest(Guid Id)
{
    public DeleteDailyMenuCommand ToCommand(Guid byAccountId) => new(Id) { ByAccountId = byAccountId };
}
