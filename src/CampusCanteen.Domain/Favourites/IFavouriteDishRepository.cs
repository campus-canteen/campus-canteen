namespace CampusCanteen.Domain.Favourites;

/// <summary>
/// Store of the students' starred dishes (R43), one per student and dish. Same contract as every repository (D13). Two
/// stars of one dish at once are a <c>Concurrency.Conflict</c> (409) when the unit of work saves (the unique index); the
/// handler retries once and then finds it. Deleting the dish or the account deletes its stars (the database's cascade).
/// </summary>
public interface IFavouriteDishRepository
{
    Task<bool> ExistsAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default);

    /// <summary>The student's starred dishes, untracked, newest first; none is an empty list.</summary>
    Task<IReadOnlyList<FavouriteDish>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default);

    Task AddAsync(FavouriteDish favourite, CancellationToken cancellationToken = default);

    /// <summary>Marks the student's star of the dish to be removed, if there is one; never fails.</summary>
    Task RemoveAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default);
}
