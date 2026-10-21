using System.Collections.Concurrent;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Infrastructure.InMemory;

public sealed class InMemoryDailyMenuRepository : IDailyMenuRepository
{
    private readonly ConcurrentDictionary<Guid, DailyMenu> _menus = new();

    public Task<Result<DailyMenu>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_menus.TryAdd(menu.Id, menu)
            ? Result<DailyMenu>.Success(menu)
            : Result<DailyMenu>.Failure(DailyMenuErrors.DuplicateId(menu.Id)));
    }

    public Task<Result<DailyMenu>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_menus.TryGetValue(id, out var menu)
            ? Result<DailyMenu>.Success(menu)
            : Result<DailyMenu>.Failure(DailyMenuErrors.NotFound(id)));
    }

    public Task<Result<DailyMenu>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var menu = _menus.Values.FirstOrDefault(item => item.Date == date);
        return Task.FromResult(menu is null
            ? Result<DailyMenu>.Failure(Error.NotFound("DailyMenu.NotFound", $"No daily menu exists for '{date}'."))
            : Result<DailyMenu>.Success(menu));
    }

    public Task<IReadOnlyList<DailyMenu>> GetAllAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var snapshot = _menus.Values
            .Where(item => (!from.HasValue || item.Date >= from.Value) && (!to.HasValue || item.Date <= to.Value))
            .OrderBy(item => item.Date)
            .ToArray();
        return Task.FromResult<IReadOnlyList<DailyMenu>>(snapshot);
    }

    public Task<Result<DailyMenu>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_menus.ContainsKey(menu.Id)) return Task.FromResult<Result<DailyMenu>>(DailyMenuErrors.NotFound(menu.Id));
        _menus[menu.Id] = menu;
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
