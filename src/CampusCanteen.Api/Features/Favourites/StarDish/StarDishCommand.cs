namespace CampusCanteen.Api.Features.Favourites.StarDish;

/// <summary>The signed-in student stars a dish (R43).</summary>
public sealed record StarDishCommand(Guid StudentId, Guid MenuItemId);
