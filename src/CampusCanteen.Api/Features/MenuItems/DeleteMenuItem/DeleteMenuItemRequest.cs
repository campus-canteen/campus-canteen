namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

/// <summary>Bound from the route with <c>[AsParameters]</c>. A successful delete has no body (204).</summary>
public sealed record DeleteMenuItemRequest(Guid Id)
{
    public DeleteMenuItemCommand ToCommand(Guid byAccountId) => new(Id) { ByAccountId = byAccountId };
}
