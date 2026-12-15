using CampusCanteen.Domain.Waitlists;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

public sealed class EfWaitlistRepository(CampusCanteenDbContext context) : IWaitlistRepository
{
    public Task<bool> ExistsAsync(Guid studentId, DateOnly menuDate, Guid menuItemId, CancellationToken cancellationToken = default) =>
        context.WaitlistEntries.AnyAsync(
            e => e.StudentId == studentId && e.MenuDate == menuDate && e.MenuItemId == menuItemId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetDishesAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default) =>
        await context.WaitlistEntries.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.MenuDate == menuDate)
            .OrderBy(e => e.CreatedAtUtc)
            .ThenBy(e => e.Id)
            .Select(e => e.MenuItemId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WaitlistEntry>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        await context.WaitlistEntries.AsNoTracking()
            .Where(e => e.StudentId == studentId)
            .OrderBy(e => e.MenuDate)
            .ThenBy(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WaitlistEntry>> GetWaitingAsync(
        DateOnly menuDate, IReadOnlyCollection<Guid> menuItemIds, CancellationToken cancellationToken = default) =>
        await context.WaitlistEntries
            .Where(e => e.MenuDate == menuDate && menuItemIds.Contains(e.MenuItemId))
            .OrderBy(e => e.CreatedAtUtc)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

    public Task AddAsync(WaitlistEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // The id is new (D21), so only (student, date, dish) can clash: the unique index refuses it at save.
        context.WaitlistEntries.Add(entry);
        return Task.CompletedTask;
    }

    public async Task RemoveAsync(Guid studentId, DateOnly menuDate, Guid menuItemId, CancellationToken cancellationToken = default)
    {
        var entry = await context.WaitlistEntries.FirstOrDefaultAsync(
            e => e.StudentId == studentId && e.MenuDate == menuDate && e.MenuItemId == menuItemId, cancellationToken);
        if (entry is not null)
        {
            context.WaitlistEntries.Remove(entry);
        }
    }

    public Task RemoveAsync(IEnumerable<WaitlistEntry> entries, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);

        context.WaitlistEntries.RemoveRange(entries);
        return Task.CompletedTask;
    }

    public async Task RemoveBeforeAsync(Guid studentId, DateOnly today, CancellationToken cancellationToken = default)
    {
        // Tracked and removed, not ExecuteDelete: the removal belongs to the caller's one save (README §8).
        var past = await context.WaitlistEntries.Where(e => e.StudentId == studentId && e.MenuDate < today).ToListAsync(cancellationToken);
        context.WaitlistEntries.RemoveRange(past);
    }
}
