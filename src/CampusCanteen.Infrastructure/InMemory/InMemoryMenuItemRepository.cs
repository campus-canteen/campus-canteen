using System.Collections.Concurrent;

using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Infrastructure.InMemory;

/// <summary>Sprint 1 store: a <see cref="ConcurrentDictionary{TKey,TValue}"/> that lives as long as the app (Singleton).</summary>
public sealed class InMemoryMenuItemRepository : IMenuItemRepository
{
    private readonly ConcurrentDictionary<Guid, MenuItem> _items = new();

    public Task<Result<MenuItem>> AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_items.TryAdd(item.Id, item)
            ? Result<MenuItem>.Success(item)
            : MenuItemErrors.DuplicateId(item.Id));
    }

    public Task<Result<MenuItem>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_items.TryGetValue(id, out var item)
            ? Result<MenuItem>.Success(item)
            : MenuItemErrors.NotFound(id));
    }

    public Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // ToArray copies the references: callers get a shallow snapshot of the set of items, but each item is the
        // live instance held by the store (D19).
        // Ordinal, not the current culture: the same order on every laptop and on the CI runner.
        return Task.FromResult<IReadOnlyList<MenuItem>>(
            _items.Values.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    public Task<IReadOnlyList<MenuItem>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult<IReadOnlyList<MenuItem>>(_items.Values.Where(item => ids.Contains(item.Id)).ToArray());
    }

    public Task<bool> ExistsWithNameAsync(string name, Guid? excludingId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(name);
        cancellationToken.ThrowIfCancellationRequested();

        // Names are stored trimmed (MenuItem), so only the candidate needs trimming.
        var candidate = name.Trim();
        return Task.FromResult(_items.Values.Any(item =>
            item.Id != excludingId && string.Equals(item.Name, candidate, StringComparison.OrdinalIgnoreCase)));
    }

    public Task<Result<MenuItem>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_items.TryGetValue(item.Id, out var current))
        {
            return Task.FromResult<Result<MenuItem>>(MenuItemErrors.NotFound(item.Id));
        }

        // TryUpdate fails only if the entry changed after TryGetValue: deleted (404) or replaced by another writer (409).
        if (!_items.TryUpdate(item.Id, item, current))
        {
            return Task.FromResult<Result<MenuItem>>(_items.ContainsKey(item.Id)
                ? ConcurrencyErrors.Conflict
                : MenuItemErrors.NotFound(item.Id));
        }

        return Task.FromResult<Result<MenuItem>>(item);
    }

    public Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_items.TryRemove(id, out _)
            ? Result.Success()
            : Result.Failure(MenuItemErrors.NotFound(id)));
    }
}
