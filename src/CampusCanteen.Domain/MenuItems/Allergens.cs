namespace CampusCanteen.Domain.MenuItems;

/// <summary>
/// The allergens a dish contains, from the EU's fixed list of 14 (Regulation (EU) No 1169/2011, Annex II; D49, R22), in the
/// list's order. A set of flags, stored as one integer: the values are never renumbered.
/// </summary>
[Flags]
public enum Allergens
{
    None = 0,

    /// <summary>Cereals containing gluten.</summary>
    Gluten = 1 << 0,
    Crustaceans = 1 << 1,
    Eggs = 1 << 2,
    Fish = 1 << 3,
    Peanuts = 1 << 4,
    Soybeans = 1 << 5,
    Milk = 1 << 6,

    /// <summary>Tree nuts.</summary>
    Nuts = 1 << 7,
    Celery = 1 << 8,
    Mustard = 1 << 9,

    /// <summary>Sesame seeds.</summary>
    Sesame = 1 << 10,

    /// <summary>Sulphur dioxide and sulphites.</summary>
    Sulphites = 1 << 11,
    Lupin = 1 << 12,
    Molluscs = 1 << 13,
}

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
