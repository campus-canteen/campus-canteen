namespace CampusCanteen.Forecasting;

/// <summary>
/// The per-dish forecast as a share of the day's total (D45, README §10.3). A dish's <b>weight</b> is the mean, over the
/// history days it was on the menu, of its share of that day's demand times the number of dishes on that menu: 1.0
/// is an average dish, 2.0 sells twice as much as one. Demand is the portions counted plus the portions turned away sold
/// out (D47), so a dish that sold out is not weighed by what was left of it to sell. A day's forecast is split over its menu's dishes in proportion
/// to their weights. Pure: no clock, no database.
/// </summary>
public sealed class DishShares
{
    /// <summary>The weight of a dish with no history: an average dish.</summary>
    public const double DefaultWeight = 1.0;

    private readonly Dictionary<Guid, DishWeight> _weights;

    private DishShares(Dictionary<Guid, DishWeight> weights)
    {
        _weights = weights;
    }

    /// <summary>
    /// The weights from the history's menus. A menu nobody wanted anything from says nothing about shares and is
    /// skipped; on any other menu a dish nobody wanted counts, with a share of 0.
    /// </summary>
    public static DishShares From(IEnumerable<MenuDish> history)
    {
        ArgumentNullException.ThrowIfNull(history);

        var sums = new Dictionary<Guid, (double Sum, int Days)>();
        foreach (var menu in history.GroupBy(dish => dish.Date))
        {
            var dishes = menu.ToList();
            var total = dishes.Sum(dish => dish.Demand);
            if (total == 0)
            {
                continue;
            }

            foreach (var dish in dishes)
            {
                var (sum, days) = sums.GetValueOrDefault(dish.MenuItemId);
                sums[dish.MenuItemId] = (sum + ((double)dish.Demand * dishes.Count / total), days + 1);
            }
        }

        return new(sums.ToDictionary(pair => pair.Key, pair => new DishWeight(pair.Value.Sum / pair.Value.Days, pair.Value.Days)));
    }

    /// <summary>The dish's weight and the history days it rests on; <see cref="DefaultWeight"/> and 0 days for a dish never served in it.</summary>
    public DishWeight WeightOf(Guid menuItemId) =>
        _weights.TryGetValue(menuItemId, out var weight) ? weight : new DishWeight(DefaultWeight, 0);

    /// <summary><paramref name="value"/> split over <paramref name="menuItemIds"/> by their weights, in their order; the parts add up to it.</summary>
    public int[] Split(int value, IReadOnlyList<Guid> menuItemIds)
    {
        ArgumentNullException.ThrowIfNull(menuItemIds);

        return Split(value, [.. menuItemIds.Select(id => WeightOf(id).Weight)]);
    }

    /// <summary>
    /// <paramref name="value"/> split in proportion to <paramref name="weights"/> by the largest remainder: each part is
    /// rounded down, then the portions left go one each to the largest remainders (the first on a tie), so the parts add
    /// up to the value. When every weight is 0, the parts are equal.
    /// </summary>
    public static int[] Split(int value, IReadOnlyList<double> weights)
    {
        ArgumentNullException.ThrowIfNull(weights);

        var sum = weights.Sum();
        var exact = weights.Select(weight => sum > 0 ? value * weight / sum : (double)value / weights.Count).ToArray();
        var parts = exact.Select(part => (int)Math.Floor(part)).ToArray();
        var largestRemainders = Enumerable.Range(0, parts.Length)
            .OrderByDescending(i => exact[i] - parts[i])
            .ThenBy(i => i)
            .Take(value - parts.Sum())
            .ToList();
        foreach (var i in largestRemainders)
        {
            parts[i]++;
        }

        return parts;
    }
}

/// <summary>A dish's weight (1.0 = an average dish) and how many history days with orders it was on the menu.</summary>
public sealed record DishWeight(double Weight, int DaysServed);
