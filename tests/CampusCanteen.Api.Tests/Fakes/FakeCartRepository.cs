using CampusCanteen.Domain.Carts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="ICartRepository"/> that honours the interface's error contract (D60). Removals take effect at
/// once (there is no change tracker). A test can make the next add or update fail, to reach the handler branches a real
/// store only hits in a race.
/// </summary>
public sealed class FakeCartRepository(params Cart[] carts) : ICartRepository
{
    private readonly List<Cart> _carts = [.. carts];

    public IReadOnlyList<Cart> Carts => _carts;

    public Error? NextAddError { get; set; }

    public Error? NextUpdateError { get; set; }

    /// <summary>Drops every cart, as a <c>Reset</c> drops what a failed attempt added (for <c>FakeUnitOfWork.OnReset</c>).</summary>
    public void Clear() => _carts.Clear();

    public Task<Result<Cart>> GetAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default)
    {
        var cart = _carts.Find(c => c.StudentId == studentId && c.MenuDate == menuDate);
        return Task.FromResult(cart is null ? CartErrors.NotFound : Result<Cart>.Success(cart));
    }

    public Task<IReadOnlyList<Cart>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Cart>>([.. _carts.Where(c => c.StudentId == studentId).OrderBy(c => c.MenuDate)]);

    public Task<Result<Cart>> AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        var error = NextAddError;
        NextAddError = null;
        if (error is not null)
        {
            return Task.FromResult<Result<Cart>>(error);
        }

        _carts.Add(cart);
        return Task.FromResult<Result<Cart>>(cart);
    }

    public Task<Result<Cart>> UpdateAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        var error = NextUpdateError;
        NextUpdateError = null;
        if (error is not null)
        {
            return Task.FromResult<Result<Cart>>(error);
        }

        return Task.FromResult(_carts.Contains(cart) ? Result<Cart>.Success(cart) : CartErrors.NotFound);
    }

    public Task RemoveAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default)
    {
        _carts.RemoveAll(c => c.StudentId == studentId && c.MenuDate == menuDate);
        return Task.CompletedTask;
    }

    public Task RemoveBeforeAsync(Guid studentId, DateOnly today, CancellationToken cancellationToken = default)
    {
        _carts.RemoveAll(c => c.StudentId == studentId && c.MenuDate < today);
        return Task.CompletedTask;
    }
}
