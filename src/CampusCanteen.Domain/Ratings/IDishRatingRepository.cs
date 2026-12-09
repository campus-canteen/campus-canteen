namespace CampusCanteen.Domain.Ratings;

/// <summary>
/// Store of the students' dish ratings (R31, D65), one per order and dish. Same contract as every repository (D13). A
/// rating has no concurrency token (the last rating wins); two first ratings of one dish of one order at once are a
/// <c>Concurrency.Conflict</c> (409) when the unit of work saves (the unique (order, dish) index).
/// </summary>
public interface IDishRatingRepository
{
    /// <summary>The order's ratings, tracked, so a changed one is saved as it is. Never fails: none is an empty list.</summary>
    Task<IReadOnlyList<DishRating>> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Adds new ratings without saving them; a clash on (order, dish) is left to the unique index at save.</summary>
    Task AddAsync(IEnumerable<DishRating> ratings, CancellationToken cancellationToken = default);
}
