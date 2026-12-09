namespace CampusCanteen.Domain.Ratings;

/// <summary>
/// One dish's rating as the student sent it (R31): thumbs up (<c>true</c>) or down (<c>false</c>). <paramref name="Liked"/>
/// is nullable only so that a missing value is refused (<c>DishRating.LikedRequired</c>) instead of read as thumbs down.
/// </summary>
public sealed record NewDishRating(Guid MenuItemId, bool? Liked);
