using CampusCanteen.Domain.Ratings;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IDishRatingRepository"/> (R31). Adds take effect at once (there is no change tracker); a changed
/// rating is the live instance handed out, as EF Core tracks it. <see cref="Clear"/> drops every rating, for
/// <c>FakeUnitOfWork.OnReset</c>.
/// </summary>
public sealed class FakeDishRatingRepository(params DishRating[] ratings) : IDishRatingRepository
{
    private readonly List<DishRating> _ratings = [.. ratings];

    public IReadOnlyList<DishRating> Ratings => _ratings;

    public void Clear() => _ratings.Clear();

    public Task<IReadOnlyList<DishRating>> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DishRating>>(_ratings.FindAll(rating => rating.OrderId == orderId));

    public Task AddAsync(IEnumerable<DishRating> ratings, CancellationToken cancellationToken = default)
    {
        _ratings.AddRange(ratings);
        return Task.CompletedTask;
    }
}
