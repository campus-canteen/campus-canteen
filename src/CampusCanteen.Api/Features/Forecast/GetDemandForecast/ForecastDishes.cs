using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Features.Forecast.GetDemandForecast;

/// <summary>
/// The per-dish part of a forecast (D45): the weights learnt from the history's menus, the target days' published
/// menus, and the dishes' names. Splits a day's portions and bounds over its menu, and lists the active dishes' weights.
/// </summary>
public sealed class ForecastDishes
{
    private readonly DishShares _shares;
    private readonly ILookup<DateOnly, Guid> _targetMenus;
    private readonly IReadOnlyList<DishInfo> _dishes;
    private readonly Dictionary<Guid, string> _names;

    public ForecastDishes(DishShares shares, IEnumerable<MenuDish> targetMenus, IReadOnlyList<DishInfo> dishes)
    {
        ArgumentNullException.ThrowIfNull(shares);
        ArgumentNullException.ThrowIfNull(targetMenus);
        ArgumentNullException.ThrowIfNull(dishes);

        _shares = shares;
        _targetMenus = targetMenus.ToLookup(dish => dish.Date, dish => dish.MenuItemId);
        _dishes = dishes;
        _names = dishes.ToDictionary(dish => dish.Id, dish => dish.Name);
    }

    /// <summary>
    /// The menu of <paramref name="date"/>, by name, each dish with its share of the day: portions by the largest
    /// remainder, so they add up to the day's; bounds split the same way and kept around the dish's portions. Empty
    /// without a menu. A dish on a menu always exists (R13), so its name is always known.
    /// </summary>
    public IReadOnlyList<GetDemandForecastDishResponse> ForDay(DateOnly date, int portions, int lower, int upper)
    {
        var ids = _targetMenus[date].OrderBy(id => _names[id], StringComparer.OrdinalIgnoreCase).ToArray();
        var portionParts = _shares.Split(portions, ids);
        var lowerParts = _shares.Split(lower, ids);
        var upperParts = _shares.Split(upper, ids);
        return [.. ids.Select((id, i) => new GetDemandForecastDishResponse(
            id, _names[id], portionParts[i], Math.Min(lowerParts[i], portionParts[i]), Math.Max(upperParts[i], portionParts[i])))];
    }

    /// <summary>Every active dish by name with its weight, rounded to 2 decimals, so a menu not yet published can be split too.</summary>
    public IReadOnlyList<GetDemandForecastDishWeightResponse> Weights() =>
    [
        .. _dishes.Where(dish => dish.IsActive)
            .OrderBy(dish => dish.Name, StringComparer.OrdinalIgnoreCase)
            .Select(dish => (dish, weight: _shares.WeightOf(dish.Id)))
            .Select(pair => new GetDemandForecastDishWeightResponse(
                pair.dish.Id, pair.dish.Name, Math.Round(pair.weight.Weight, 2, MidpointRounding.AwayFromZero), pair.weight.DaysServed)),
    ];
}
