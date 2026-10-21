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

        // ToArray copies: callers get a snapshot, not a view of the live dictionary.
        return Task.FromResult<IReadOnlyList<MenuItem>>(_items.Values.OrderBy(item => item.Name).ToArray());
    }

    public Task<Result<MenuItem>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_items.TryGetValue(item.Id, out var current) || !_items.TryUpdate(item.Id, item, current))
        {
            return Task.FromResult<Result<MenuItem>>(MenuItemErrors.NotFound(item.Id));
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
