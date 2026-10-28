namespace CampusCanteen.Domain.DailyMenus;

/// <summary>
/// Store of daily menus. Every implementation (in-memory in Sprint 1, EF Core from Sprint 2) reports expected failures
/// with exactly these codes and never with <c>null</c> or an exception (D13).
/// </summary>
public interface IDailyMenuRepository
{
    /// <summary>
    /// Fails with <c>DailyMenu.AlreadyPublished</c> (409) when a menu exists for the same date (R9, like a unique index),
    /// or <c>DailyMenu.DuplicateId</c> (409) when a menu with the same id exists.
    /// </summary>
    Task<Result<DailyMenu>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default);

    /// <summary>Fails with <c>DailyMenu.NotFound</c> (404).</summary>
    Task<Result<DailyMenu>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Fails with <c>DailyMenu.NotFound</c> (404) when no menu is published for the date.</summary>
    Task<Result<DailyMenu>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>A snapshot of the menus in the inclusive range (either bound optional), ordered by date; never fails.</summary>
    Task<IReadOnlyList<DailyMenu>> GetAllAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default);

    /// <summary>Whether any daily menu, past or future, has the dish on it (R13); never fails.</summary>
    Task<bool> IsMenuItemUsedAsync(Guid menuItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fails with <c>DailyMenu.NotFound</c> (404) when the menu no longer exists. A tracked menu is checked when the unit
    /// of work saves: <c>Concurrency.Conflict</c> (409, R5) when another request changed or removed one of its dishes
    /// or slots since it was read (their <c>Version</c>, D14).
    /// </summary>
    Task<Result<DailyMenu>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default);

    /// <summary>Fails with <c>DailyMenu.NotFound</c> (404).</summary>
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
