using CampusCanteen.Domain.Favourites;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

public sealed class EfFavouriteDishRepository(CampusCanteenDbContext context) : IFavouriteDishRepository
{
    public Task<bool> ExistsAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default) =>
        context.FavouriteDishes.AnyAsync(f => f.StudentId == studentId && f.MenuItemId == menuItemId, cancellationToken);

    public async Task<IReadOnlyList<FavouriteDish>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        await context.FavouriteDishes.AsNoTracking()
            .Where(f => f.StudentId == studentId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .ThenByDescending(f => f.Id)
            .ToListAsync(cancellationToken);

    public Task AddAsync(FavouriteDish favourite, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(favourite);

        // The id is new (D21), so only (student, dish) can clash: the unique index refuses it at save.
        context.FavouriteDishes.Add(favourite);
        return Task.CompletedTask;
    }

    public async Task RemoveAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default)
    {
        // Tracked and removed, not ExecuteDelete: the removal belongs to the caller's one save (README §8).
        var favourite = await context.FavouriteDishes.FirstOrDefaultAsync(
            f => f.StudentId == studentId && f.MenuItemId == menuItemId, cancellationToken);
        if (favourite is not null)
        {
            context.FavouriteDishes.Remove(favourite);
        }
    }
}
