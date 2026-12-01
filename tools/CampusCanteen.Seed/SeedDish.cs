using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Seed;

/// <summary>A SYNTHETIC dish the seeder adds once, and its share of the portions ordered.</summary>
internal sealed record SeedDish(string Name, string Category, decimal Price, double Share, string Description, Allergens Allergens);
