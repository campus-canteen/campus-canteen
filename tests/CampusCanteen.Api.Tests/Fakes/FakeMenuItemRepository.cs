using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IMenuItemRepository"/> that honours the interface's error contract. A test can make the next
/// add or update fail, to reach the handler branches a real store only hits in a race.
/// </summary>
public sealed class FakeMenuItemRepository(params MenuItem[] items) : IMenuItemRepository
{
    private readonly List<MenuItem> _items = [.. items];

    public IReadOnlyList<MenuItem> Items => _items;

    public Error? NextAddError { get; set; }

    public Error? NextUpdateError { get; set; }

    public Task<Result<MenuItem>> AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        if (NextAddError is { } error)
        {
            NextAddError = null;
            return Task.FromResult<Result<MenuItem>>(error);
        }

        if (_items.Exists(existing => existing.Id == item.Id))
        {
            return Task.FromResult<Result<MenuItem>>(MenuItemErrors.DuplicateId(item.Id));
        }

        _items.Add(item);
        return Task.FromResult<Result<MenuItem>>(item);
    }

    public Task<Result<MenuItem>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = _items.Find(existing => existing.Id == id);
        return Task.FromResult(item is null ? MenuItemErrors.NotFound(id) : Result<MenuItem>.Success(item));
    }

    public Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MenuItem>>([.. _items.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)]);

    /// <summary>Runs while the dishes are read, for a test that moves the clock during a handler's reads.</summary>
    public Action? WhileReadingByIds { get; set; }

    public Task<IReadOnlyList<MenuItem>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        WhileReadingByIds?.Invoke();
        return Task.FromResult<IReadOnlyList<MenuItem>>([.. _items.Where(item => ids.Contains(item.Id))]);
    }

    public Task<bool> ExistsWithNameAsync(string name, Guid? excludingId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Exists(item =>
            item.Id != excludingId && string.Equals(item.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)));

    public Task<Result<MenuItem>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        if (NextUpdateError is { } error)
        {
            NextUpdateError = null;
            return Task.FromResult<Result<MenuItem>>(error);
        }

        return Task.FromResult(_items.Contains(item) ? Result<MenuItem>.Success(item) : MenuItemErrors.NotFound(item.Id));
    }

    /// <summary>Fails the next delete with this error (a dish another request deleted after it was read).</summary>
    public Error? NextDeleteError { get; set; }

    public Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (NextDeleteError is { } error)
        {
            NextDeleteError = null;
            return Task.FromResult(Result.Failure(error));
        }

        return Task.FromResult(_items.RemoveAll(item => item.Id == id) > 0 ? Result.Success() : MenuItemErrors.NotFound(id));
    }
}
