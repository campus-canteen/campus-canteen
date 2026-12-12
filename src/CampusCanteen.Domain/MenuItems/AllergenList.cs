namespace CampusCanteen.Domain.MenuItems;

/// <summary>Turns allergen names into <see cref="Allergens"/> and back (R22): the API speaks names, never numbers.</summary>
public static class AllergenList
{
    /// <summary>Every allergen of the list, in the list's order.</summary>
    public static IReadOnlyList<Allergens> Ordered { get; } =
    [
        Allergens.Gluten, Allergens.Crustaceans, Allergens.Eggs, Allergens.Fish, Allergens.Peanuts, Allergens.Soybeans,
        Allergens.Milk, Allergens.Nuts, Allergens.Celery, Allergens.Mustard, Allergens.Sesame, Allergens.Sulphites,
        Allergens.Lupin, Allergens.Molluscs,
    ];

    /// <summary>The 14 flags together: a value with any other bit set is not from the list.</summary>
    public static Allergens All { get; } = Ordered.Aggregate(Allergens.None, (all, allergen) => all | allergen);

    /// <summary><c>true</c> when every flag set is one of the list's 14.</summary>
    public static bool IsFromList(Allergens allergens) => (allergens & ~All) == Allergens.None;

    /// <summary>
    /// The set named by <paramref name="names"/>: matched case-insensitively and trimmed, a name given twice counts once,
    /// <c>null</c> or empty is none. A name that is not on the list (a number included) is <c>MenuItem.UnknownAllergen</c>.
    /// </summary>
    public static Result<Allergens> Parse(IEnumerable<string?>? names)
    {
        var allergens = Allergens.None;
        foreach (var name in names ?? [])
        {
            var match = Ordered.FirstOrDefault(allergen => string.Equals(allergen.ToString(), name?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match == Allergens.None)
            {
                return MenuItemErrors.UnknownAllergen(name);
            }

            allergens |= match;
        }

        return allergens;
    }

    /// <summary>The names of the allergens set, in the list's order; none is an empty list.</summary>
    public static IReadOnlyList<string> Names(Allergens allergens) =>
        Ordered.Where(allergen => allergens.HasFlag(allergen)).Select(allergen => allergen.ToString()).ToArray();
}
