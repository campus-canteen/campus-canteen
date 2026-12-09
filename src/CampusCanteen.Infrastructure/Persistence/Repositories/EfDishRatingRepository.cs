using CampusCanteen.Domain.Ratings;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>EF Core store of the students' dish ratings (R31, D65). Same contract as the interface (D13). It never saves.</summary>
public sealed class EfDishRatingRepository(CampusCanteenDbContext context) : IDishRatingRepository
{
    public async Task<IReadOnlyList<DishRating>> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await context.DishRatings.Where(rating => rating.OrderId == orderId).ToListAsync(cancellationToken);

    public Task AddAsync(IEnumerable<DishRating> ratings, CancellationToken cancellationToken = default)
    {
        // The ids are new (D21), so only (order, dish) can clash: the unique index refuses it at save (Concurrency.Conflict).
        context.DishRatings.AddRange(ratings);
        return Task.CompletedTask;
    }
}
