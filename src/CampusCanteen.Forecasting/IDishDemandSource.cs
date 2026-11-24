namespace CampusCanteen.Forecasting;

/// <summary>
/// What the per-dish forecast reads (D45): which dishes each menu had, with the portions counted for each (D6, the same
/// counting as the daily series), and the dishes themselves. Infrastructure implements it; read-only.
/// </summary>
public interface IDishDemandSource
{
    /// <summary>One <see cref="MenuDish"/> per dish on every menu dated in [<paramref name="from"/>, <paramref name="to"/>], with 0 for a dish nobody ordered, ordered by date.</summary>
    Task<IReadOnlyList<MenuDish>> GetMenuDishesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>Every dish, active or not (a published menu may hold one deactivated since).</summary>
    Task<IReadOnlyList<DishInfo>> GetDishesAsync(CancellationToken cancellationToken = default);
}

/// <summary>One dish on the menu of one date and the portions counted for it (D6: non-cancelled orders, no-shows included).</summary>
public sealed record MenuDish(DateOnly Date, Guid MenuItemId, int Portions);

/// <summary>A dish's name and whether it is active, for the response.</summary>
public sealed record DishInfo(Guid Id, string Name, bool IsActive);
