using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Seed;

/// <summary>
/// A SYNTHETIC dish the seeder adds once, its share of the portions ordered, and <paramref name="LikedShare"/>: the
/// share of its ratings that are thumbs up, different per dish so the ratings tell the dishes apart.
/// </summary>
internal sealed record SeedDish(
    string Name,
    string Category,
    decimal Price,
    double Share,
    string Description,
    Allergens Allergens,
    double LikedShare);
