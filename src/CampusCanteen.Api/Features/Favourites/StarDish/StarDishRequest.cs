namespace CampusCanteen.Api.Features.Favourites.StarDish;

/// <summary>The dish from the route, bound with <c>[AsParameters]</c>; the student is the signed-in account (D42).</summary>
public sealed record StarDishRequest(Guid MenuItemId)
{
    public StarDishCommand ToCommand(Guid studentId) => new(studentId, MenuItemId);
}
