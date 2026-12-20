using CampusCanteen.Domain.Favourites;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>In-memory <see cref="IFavouriteDishRepository"/> (R43). Adds and removals take effect at once.</summary>
public sealed class FakeFavouriteDishRepository(params FavouriteDish[] favourites) : IFavouriteDishRepository
{
    private readonly List<FavouriteDish> _favourites = [.. favourites];

    public IReadOnlyList<FavouriteDish> Favourites => _favourites;

    /// <summary>Drops every star, as a <c>Reset</c> drops what a failed attempt added (for <c>FakeUnitOfWork.OnReset</c>).</summary>
    public void Clear() => _favourites.Clear();

    public Task<bool> ExistsAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_favourites.Exists(f => f.StudentId == studentId && f.MenuItemId == menuItemId));

    public Task<IReadOnlyList<FavouriteDish>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FavouriteDish>>(
            [.. _favourites.Where(f => f.StudentId == studentId).OrderByDescending(f => f.CreatedAtUtc).ThenByDescending(f => f.Id)]);

    public Task AddAsync(FavouriteDish favourite, CancellationToken cancellationToken = default)
    {
        _favourites.Add(favourite);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid studentId, Guid menuItemId, CancellationToken cancellationToken = default)
    {
        _favourites.RemoveAll(f => f.StudentId == studentId && f.MenuItemId == menuItemId);
        return Task.CompletedTask;
    }
}
