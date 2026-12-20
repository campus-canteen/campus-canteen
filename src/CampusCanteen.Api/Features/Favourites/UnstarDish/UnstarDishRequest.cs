namespace CampusCanteen.Api.Features.Favourites.UnstarDish;

/// <summary>The dish from the route, bound with <c>[AsParameters]</c>; the student is the signed-in account (D42).</summary>
public sealed record UnstarDishRequest(Guid MenuItemId)
{
    public UnstarDishCommand ToCommand(Guid studentId) => new(studentId, MenuItemId);
}
