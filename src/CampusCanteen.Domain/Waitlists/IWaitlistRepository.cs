namespace CampusCanteen.Domain.Waitlists;

/// <summary>
/// Store of the waitlists for sold-out dishes (D70), one entry per student, menu date and dish. Same contract as every
/// repository (D13). Two joins of one entry at once are a <c>Concurrency.Conflict</c> (409) when the unit of work saves
/// (the unique index); the handler retries once and then finds it.
/// </summary>
public interface IWaitlistRepository
{
    Task<bool> ExistsAsync(Guid studentId, DateOnly menuDate, Guid menuItemId, CancellationToken cancellationToken = default);

    /// <summary>The dishes the student waits for on the date, untracked; none is an empty list.</summary>
    Task<IReadOnlyList<Guid>> GetDishesAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default);

    /// <summary>Every entry of the student, untracked, by menu date (D68's export); none is an empty list.</summary>
    Task<IReadOnlyList<WaitlistEntry>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>Everyone waiting for any of the dishes on the date, tracked, oldest first; none is an empty list.</summary>
    Task<IReadOnlyList<WaitlistEntry>> GetWaitingAsync(DateOnly menuDate, IReadOnlyCollection<Guid> menuItemIds, CancellationToken cancellationToken = default);

    Task AddAsync(WaitlistEntry entry, CancellationToken cancellationToken = default);

    /// <summary>Marks the student's entry to be removed, if there is one; never fails.</summary>
    Task RemoveAsync(Guid studentId, DateOnly menuDate, Guid menuItemId, CancellationToken cancellationToken = default);

    /// <summary>Marks entries already read (from <see cref="GetWaitingAsync"/>) to be removed; never fails.</summary>
    Task RemoveAsync(IEnumerable<WaitlistEntry> entries, CancellationToken cancellationToken = default);

    /// <summary>Marks the student's entries for days before <paramref name="today"/> to be removed (as carts, D60); never fails.</summary>
    Task RemoveBeforeAsync(Guid studentId, DateOnly today, CancellationToken cancellationToken = default);
}
