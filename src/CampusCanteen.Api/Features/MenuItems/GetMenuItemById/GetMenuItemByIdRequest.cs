namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

/// <summary>Bound from the route with <c>[AsParameters]</c>.</summary>
public sealed record GetMenuItemByIdRequest(Guid Id)
{
    public GetMenuItemByIdQuery ToQuery() => new(Id);
}
