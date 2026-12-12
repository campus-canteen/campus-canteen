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
