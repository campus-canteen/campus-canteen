using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>The menus' dishes and the dishes it is given; menu dishes filtered to the range asked for, by date, as the EF source returns them.</summary>
public sealed class FakeDishDemandSource(IReadOnlyList<MenuDish> menuDishes, IReadOnlyList<DishInfo> dishes) : IDishDemandSource
{
    public FakeDishDemandSource()
        : this([], [])
    {
    }

    public Task<IReadOnlyList<MenuDish>> GetMenuDishesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MenuDish>>([.. menuDishes.Where(dish => dish.Date >= from && dish.Date <= to).OrderBy(dish => dish.Date)]);

    public Task<IReadOnlyList<DishInfo>> GetDishesAsync(CancellationToken cancellationToken = default) => Task.FromResult(dishes);
}
