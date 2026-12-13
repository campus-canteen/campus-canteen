using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Common;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>EF Core store of the students' carts (D60). Same error contract as the interface (D13). It never saves.</summary>
public sealed class EfCartRepository(CampusCanteenDbContext context) : ICartRepository
{
    public async Task<Result<Cart>> GetAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default)
    {
        var cart = await context.Carts.FirstOrDefaultAsync(
            c => c.StudentId == studentId && c.MenuDate == menuDate, cancellationToken);
        return cart is null ? CartErrors.NotFound : cart;
    }

    public async Task<IReadOnlyList<Cart>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        await context.Carts.AsNoTracking().Where(c => c.StudentId == studentId).OrderBy(c => c.MenuDate).ToListAsync(cancellationToken);

    public Task<Result<Cart>> AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cart);

        // The id is new (D21), so only (student, date) can clash: the unique index refuses it at save (Concurrency.Conflict).
        context.Carts.Add(cart);
        return Task.FromResult<Result<Cart>>(cart);
    }

    public async Task<Result<Cart>> UpdateAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cart);

        // Read tracked by GetAsync: its changes are saved as they are.
        if (context.Entry(cart).State != EntityState.Detached)
        {
            return cart;
        }

        if (!await context.Carts.AnyAsync(c => c.Id == cart.Id, cancellationToken))
        {
            return CartErrors.NotFound;
        }

        context.Carts.Update(cart);
        return cart;
    }

    public async Task RemoveAsync(Guid studentId, DateOnly menuDate, CancellationToken cancellationToken = default)
    {
        var cart = await context.Carts.FirstOrDefaultAsync(
            c => c.StudentId == studentId && c.MenuDate == menuDate, cancellationToken);
        if (cart is not null)
        {
            context.Carts.Remove(cart);
        }
    }

    public async Task RemoveBeforeAsync(Guid studentId, DateOnly today, CancellationToken cancellationToken = default)
    {
        // Tracked and removed, not ExecuteDelete: the removal belongs to the caller's one save (README §8).
        var past = await context.Carts.Where(c => c.StudentId == studentId && c.MenuDate < today).ToListAsync(cancellationToken);
        context.Carts.RemoveRange(past);
    }
}
