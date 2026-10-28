namespace CampusCanteen.Domain.MenuItems;

/// <summary>
/// Store of menu items. Every implementation (in-memory in Sprint 1, EF Core from Sprint 2) reports expected failures
/// with exactly these codes and never with <c>null</c> or an exception (D13).
/// </summary>
public interface IMenuItemRepository
{
    /// <summary>Fails with <c>MenuItem.DuplicateId</c> (409) when an item with the same id exists.</summary>
    Task<Result<MenuItem>> AddAsync(MenuItem item, CancellationToken cancellationToken = default);

    /// <summary>Fails with <c>MenuItem.NotFound</c> (404).</summary>
    Task<Result<MenuItem>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>A snapshot of all items ordered by name (ordinal, case-insensitive); never fails.</summary>
    Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>The items among <paramref name="ids"/> that exist, in any order; unknown ids are simply absent. Never fails.</summary>
    Task<IReadOnlyList<MenuItem>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether another item already has <paramref name="name"/>, compared trimmed and case-insensitive (R12).
    /// <paramref name="excludingId"/> leaves the item being renamed out of the comparison.
    /// </summary>
    Task<bool> ExistsWithNameAsync(string name, Guid? excludingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fails with <c>MenuItem.NotFound</c> (404) when the item no longer exists. A tracked item is checked when the unit
    /// of work saves: <c>Concurrency.Conflict</c> (409) when another request deleted it or took its name since it was
    /// read. Items have no concurrency token (D14), so two edits at the same time are last-write-wins.
    /// </summary>
    Task<Result<MenuItem>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default);

    /// <summary>Fails with <c>MenuItem.NotFound</c> (404).</summary>
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
