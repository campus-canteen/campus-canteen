using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core store of daily menus with their entries and slots. Same error contract as the interface (D13). It never
/// saves: the unit of work does, once per command.
/// </summary>
public sealed class EfDailyMenuRepository(CampusCanteenDbContext context) : IDailyMenuRepository
{
    public async Task<Result<DailyMenu>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(menu);

        if (await context.DailyMenus.AnyAsync(m => m.Id == menu.Id, cancellationToken))
        {
            return DailyMenuErrors.DuplicateId(menu.Id);
        }

        // R9: checked here for a clear error; the unique index on Date still stops two racing requests.
        if (await context.DailyMenus.AnyAsync(m => m.Date == menu.Date, cancellationToken))
        {
            return DailyMenuErrors.AlreadyPublished(menu.Date);
        }

        context.DailyMenus.Add(menu);
        return menu;
    }

    public async Task<Result<DailyMenu>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var menu = await WithChildren().FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        return menu is null ? DailyMenuErrors.NotFound(id) : menu;
    }

    public async Task<Result<DailyMenu>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var menu = await WithChildren().FirstOrDefaultAsync(m => m.Date == date, cancellationToken);
        return menu is null ? DailyMenuErrors.NotFoundForDate(date) : menu;
    }

    public async Task<IReadOnlyList<DailyMenu>> GetAllAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default) =>
        await WithChildren()
            .AsNoTracking()
            .Where(m => (from == null || m.Date >= from) && (to == null || m.Date <= to))
            .OrderBy(m => m.Date)
            .ToListAsync(cancellationToken);

    public Task<bool> IsMenuItemUsedAsync(Guid menuItemId, CancellationToken cancellationToken = default) =>
        context.Set<DailyMenuEntry>().AnyAsync(e => e.MenuItemId == menuItemId, cancellationToken);

    public async Task<Result<DailyMenu>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(menu);

        // A tracked menu is saved by the unit of work; a stale Version on an entry or slot fails there (R5).
        if (context.Entry(menu).State != EntityState.Detached)
        {
            return menu;
        }

        if (!await context.DailyMenus.AnyAsync(m => m.Id == menu.Id, cancellationToken))
        {
            return DailyMenuErrors.NotFound(menu.Id);
        }

        context.DailyMenus.Update(menu);
        return menu;
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var menu = await context.DailyMenus.FindAsync([id], cancellationToken);
        if (menu is null)
        {
            return DailyMenuErrors.NotFound(id);
        }

        // Entries and slots go with it (cascade).
        context.DailyMenus.Remove(menu);
        return Result.Success();
    }

    private IQueryable<DailyMenu> WithChildren() =>
        context.DailyMenus.Include(m => m.Entries).Include(m => m.Slots);
}
