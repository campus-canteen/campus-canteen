namespace CampusCanteen.Domain.Carts;

/// <summary>
/// Store of the students' carts, one per student and menu date (D60). Same contract as every repository (D13): expected
/// failures with exactly these codes, never <c>null</c> or an exception. A cart has no concurrency token (the last save
/// wins); two first saves of one cart at once are a <c>Concurrency.Conflict</c> (409) when the unit of work saves (the
/// unique (student, date) index), and so is a cart that another request removed while this one changed it.
/// </summary>
public interface ICartRepository
{
    /// <summary>The student's cart for the date, tracked. Fails with <c>Cart.NotFound</c> (404).</summary>
    Task<Result<Cart>> GetAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default);

    /// <summary>Every cart of the student, untracked, by menu date (D68's export); none is an empty list.</summary>
    Task<IReadOnlyList<Cart>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>Adds a new cart; a clash on (student, date) is left to the unique index at save.</summary>
    Task<Result<Cart>> AddAsync(Cart cart, CancellationToken cancellationToken = default);

    /// <summary>Marks a changed cart to be saved. Fails with <c>Cart.NotFound</c> (404) when it no longer exists.</summary>
    Task<Result<Cart>> UpdateAsync(Cart cart, CancellationToken cancellationToken = default);

    /// <summary>Marks the student's cart for the date to be removed, if there is one; never fails.</summary>
    Task RemoveAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default);

    /// <summary>Marks the student's carts for days before <paramref name="today"/> to be removed (D60); never fails.</summary>
    Task RemoveBeforeAsync(Guid studentId, DateOnly today, CancellationToken cancellationToken = default);
}
