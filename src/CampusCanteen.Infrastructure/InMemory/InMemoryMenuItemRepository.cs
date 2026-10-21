using System.Collections.Concurrent;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Infrastructure.InMemory;

public sealed class InMemoryMenuItemRepository : IMenuItemRepository
{
    private readonly ConcurrentDictionary<Guid, MenuItem> _items = new();

    public Task<Result<MenuItem>> AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_items.TryAdd(item.Id, item)
            ? Result<MenuItem>.Success(item)
            : Result<MenuItem>.Failure(MenuItemErrors.DuplicateId(item.Id)));
    }

    public Task<Result<MenuItem>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_items.TryGetValue(id, out var item)
            ? Result<MenuItem>.Success(item)
            : Result<MenuItem>.Failure(MenuItemErrors.NotFound(id)));
    }

    public Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<MenuItem>>(_items.Values.ToArray());
    }

    public Task<Result<MenuItem>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_items.ContainsKey(item.Id)) return Task.FromResult<Result<MenuItem>>(MenuItemErrors.NotFound(item.Id));
        _items[item.Id] = item;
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
