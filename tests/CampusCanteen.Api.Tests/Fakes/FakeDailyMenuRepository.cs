using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IDailyMenuRepository"/> that honours the interface's error contract (one menu per date,
/// not found, duplicate id). A test can make the next update or delete fail.
/// </summary>
public sealed class FakeDailyMenuRepository(params DailyMenu[] menus) : IDailyMenuRepository
{
    private readonly List<DailyMenu> _menus = [.. menus];

    public IReadOnlyList<DailyMenu> Menus => _menus;

    public Error? NextUpdateError { get; set; }

    public Error? NextDeleteError { get; set; }

    public Task<Result<DailyMenu>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        if (_menus.Exists(existing => existing.Id == menu.Id))
        {
            return Task.FromResult<Result<DailyMenu>>(DailyMenuErrors.DuplicateId(menu.Id));
        }

        if (_menus.Exists(existing => existing.Date == menu.Date))
        {
            return Task.FromResult<Result<DailyMenu>>(DailyMenuErrors.AlreadyPublished(menu.Date));
        }

        _menus.Add(menu);
        return Task.FromResult<Result<DailyMenu>>(menu);
    }

    public Task<Result<DailyMenu>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var menu = _menus.Find(existing => existing.Id == id);
        return Task.FromResult(menu is null ? DailyMenuErrors.NotFound(id) : Result<DailyMenu>.Success(menu));
    }

    public Task<Result<DailyMenu>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var menu = _menus.Find(existing => existing.Date == date);
        return Task.FromResult(menu is null ? DailyMenuErrors.NotFoundForDate(date) : Result<DailyMenu>.Success(menu));
    }

    public Task<IReadOnlyList<DailyMenu>> GetAllAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DailyMenu>>(
            [.. _menus.Where(menu => (from is null || menu.Date >= from) && (to is null || menu.Date <= to)).OrderBy(menu => menu.Date)]);

    public Task<bool> IsMenuItemUsedAsync(Guid menuItemId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_menus.Exists(menu => menu.Entries.Any(entry => entry.MenuItemId == menuItemId)));

    public Task<Result<DailyMenu>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        if (NextUpdateError is { } error)
        {
            NextUpdateError = null;
            return Task.FromResult<Result<DailyMenu>>(error);
        }

        return Task.FromResult(_menus.Contains(menu) ? Result<DailyMenu>.Success(menu) : DailyMenuErrors.NotFound(menu.Id));
    }

    public Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (NextDeleteError is { } error)
        {
            NextDeleteError = null;
            return Task.FromResult<Result>(error);
        }

        return Task.FromResult(_menus.RemoveAll(menu => menu.Id == id) > 0 ? Result.Success() : DailyMenuErrors.NotFound(id));
    }
}
