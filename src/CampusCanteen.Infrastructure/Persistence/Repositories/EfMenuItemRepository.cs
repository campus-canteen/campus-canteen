using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core store of menu items. Same error contract as the interface (D13). It never saves: the unit of work does,
/// once per command.
/// </summary>
public sealed class EfMenuItemRepository(CampusCanteenDbContext context) : IMenuItemRepository
{
    public async Task<Result<MenuItem>> AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (await context.MenuItems.AnyAsync(m => m.Id == item.Id, cancellationToken))
        {
            return MenuItemErrors.DuplicateId(item.Id);
        }

        context.MenuItems.Add(item);
        return item;
    }

    public async Task<Result<MenuItem>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await context.MenuItems.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        return item is null ? MenuItemErrors.NotFound(id) : item;
    }

    public async Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default) =>
        // Name uses the NOCASE collation, so the order is case-insensitive, as the interface states.
        await context.MenuItems.AsNoTracking().OrderBy(m => m.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MenuItem>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        return await context.MenuItems.AsNoTracking().Where(m => ids.Contains(m.Id)).ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsWithNameAsync(string name, Guid? excludingId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(name);

        // Names are stored trimmed (MenuItem); the NOCASE collation makes the comparison case-insensitive.
        var candidate = name.Trim();
        return context.MenuItems.AnyAsync(
            m => m.Name == candidate && (excludingId == null || m.Id != excludingId.Value),
            cancellationToken);
    }

    public async Task<Result<MenuItem>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        // A tracked item is saved by the unit of work; if another request deleted it meanwhile, the save fails
        // with a concurrency conflict.
        if (context.Entry(item).State != EntityState.Detached)
        {
            return item;
        }

        if (!await context.MenuItems.AnyAsync(m => m.Id == item.Id, cancellationToken))
        {
            return MenuItemErrors.NotFound(item.Id);
        }

        context.MenuItems.Update(item);
        return item;
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await context.MenuItems.FindAsync([id], cancellationToken);
        if (item is null)
        {
            return MenuItemErrors.NotFound(id);
        }

        context.MenuItems.Remove(item);
        return Result.Success();
    }
}
