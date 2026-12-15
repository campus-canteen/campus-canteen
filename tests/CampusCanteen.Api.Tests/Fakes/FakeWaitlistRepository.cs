using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>In-memory <see cref="IWaitlistRepository"/> (D70). Adds and removals take effect at once.</summary>
public sealed class FakeWaitlistRepository(params WaitlistEntry[] entries) : IWaitlistRepository
{
    private readonly List<WaitlistEntry> _entries = [.. entries];

    public IReadOnlyList<WaitlistEntry> Entries => _entries;

    /// <summary>Drops every entry, as a <c>Reset</c> drops what a failed attempt added (for <c>FakeUnitOfWork.OnReset</c>).</summary>
    public void Clear() => _entries.Clear();

    public Task<bool> ExistsAsync(Guid studentId, DateOnly menuDate, Guid menuItemId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_entries.Exists(e => e.StudentId == studentId && e.MenuDate == menuDate && e.MenuItemId == menuItemId));

    public Task<IReadOnlyList<Guid>> GetDishesAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(
            [.. _entries.Where(e => e.StudentId == studentId && e.MenuDate == menuDate).OrderBy(e => e.CreatedAtUtc).Select(e => e.MenuItemId)]);

    public Task<IReadOnlyList<WaitlistEntry>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<WaitlistEntry>>([.. _entries.Where(e => e.StudentId == studentId).OrderBy(e => e.MenuDate)]);

    public Task<IReadOnlyList<WaitlistEntry>> GetWaitingAsync(
        DateOnly menuDate, IReadOnlyCollection<Guid> menuItemIds, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<WaitlistEntry>>(
            [.. _entries.Where(e => e.MenuDate == menuDate && menuItemIds.Contains(e.MenuItemId)).OrderBy(e => e.CreatedAtUtc)]);

    public Task AddAsync(WaitlistEntry entry, CancellationToken cancellationToken = default)
    {
        _entries.Add(entry);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid studentId, DateOnly menuDate, Guid menuItemId, CancellationToken cancellationToken = default)
    {
        _entries.RemoveAll(e => e.StudentId == studentId && e.MenuDate == menuDate && e.MenuItemId == menuItemId);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(IEnumerable<WaitlistEntry> entries, CancellationToken cancellationToken = default)
    {
        List<WaitlistEntry> removed = [.. entries];
        _entries.RemoveAll(removed.Contains);
        return Task.CompletedTask;
    }

    public Task RemoveBeforeAsync(Guid studentId, DateOnly today, CancellationToken cancellationToken = default)
    {
        _entries.RemoveAll(e => e.StudentId == studentId && e.MenuDate < today);
        return Task.CompletedTask;
    }
}
