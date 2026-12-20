namespace CampusCanteen.Api.Features.Favourites.UnstarDish;

/// <summary>The signed-in student unstars a dish (R43).</summary>
public sealed record UnstarDishCommand(Guid StudentId, Guid MenuItemId);
