using System.Collections.Concurrent;

using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Infrastructure.InMemory;

/// <summary>
/// Sprint 1 store: a <see cref="ConcurrentDictionary{TKey,TValue}"/> that lives as long as the app (Singleton).
/// Like the unique index planned for SQLite, it refuses a second menu for the same date.
/// </summary>
public sealed class InMemoryDailyMenuRepository : IDailyMenuRepository
{
    private readonly ConcurrentDictionary<Guid, DailyMenu> _menus = new();
    private readonly Lock _addLock = new();

    public Task<Result<DailyMenu>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(menu);
        cancellationToken.ThrowIfCancellationRequested();

        // Check-then-add must be atomic, or two requests for the same date could both pass the check.
        lock (_addLock)
        {
            if (_menus.Values.Any(existing => existing.Date == menu.Date && existing.Id != menu.Id))
            {
                return Task.FromResult<Result<DailyMenu>>(DailyMenuErrors.AlreadyPublished(menu.Date));
            }

            // TryAdd never overwrites, so a duplicate id is refused even if another insert path appears later.
            if (!_menus.TryAdd(menu.Id, menu))
            {
                return Task.FromResult<Result<DailyMenu>>(DailyMenuErrors.DuplicateId(menu.Id));
            }
        }

        return Task.FromResult<Result<DailyMenu>>(menu);
    }

    public Task<Result<DailyMenu>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_menus.TryGetValue(id, out var menu)
            ? Result<DailyMenu>.Success(menu)
            : DailyMenuErrors.NotFound(id));
    }

    public Task<Result<DailyMenu>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var menu = _menus.Values.FirstOrDefault(existing => existing.Date == date);
        return Task.FromResult(menu is null
            ? DailyMenuErrors.NotFoundForDate(date)
            : Result<DailyMenu>.Success(menu));
    }

    public Task<IReadOnlyList<DailyMenu>> GetAllAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // ToArray copies the references: callers get a shallow snapshot of the set of menus, but each menu is the
        // live instance held by the store (D19).
        var snapshot = _menus.Values
            .Where(menu => (from is null || menu.Date >= from) && (to is null || menu.Date <= to))
            .OrderBy(menu => menu.Date)
            .ToArray();
        return Task.FromResult<IReadOnlyList<DailyMenu>>(snapshot);
    }

    public Task<bool> IsMenuItemUsedAsync(Guid menuItemId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_menus.Values.Any(menu => menu.Entries.Any(entry => entry.MenuItemId == menuItemId)));
    }

    public Task<Result<DailyMenu>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(menu);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_menus.TryGetValue(menu.Id, out var current))
        {
            return Task.FromResult<Result<DailyMenu>>(DailyMenuErrors.NotFound(menu.Id));
        }

        // TryUpdate fails only if the entry changed after TryGetValue: deleted (404) or replaced by another writer (409).
        if (!_menus.TryUpdate(menu.Id, menu, current))
        {
            return Task.FromResult<Result<DailyMenu>>(_menus.ContainsKey(menu.Id)
                ? ConcurrencyErrors.Conflict
                : DailyMenuErrors.NotFound(menu.Id));
        }

        return Task.FromResult<Result<DailyMenu>>(menu);
    }

    public Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_menus.TryRemove(id, out _)
            ? Result.Success()
            : Result.Failure(DailyMenuErrors.NotFound(id)));
    }
}
