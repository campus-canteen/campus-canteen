using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>EF Core store of the students' wallets (D66). Same error contract as the interface (D13). It never saves.</summary>
public sealed class EfWalletRepository(CampusCanteenDbContext context) : IWalletRepository
{
    public async Task<Result<Wallet>> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        // Oldest first, as Wallet.Entries promises: without an order SQLite returns the rows in no fixed order.
        var wallet = await context.Wallets
            .Include(wallet => wallet.Entries.OrderBy(entry => entry.CreatedAtUtc).ThenBy(entry => entry.Id))
            .FirstOrDefaultAsync(wallet => wallet.StudentId == studentId, cancellationToken);
        return wallet is null ? WalletErrors.NotFound(studentId) : wallet;
    }

    public async Task<Result<Wallet>> AddAsync(Wallet wallet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wallet);

        // A wallet opened by a racing request meanwhile is left to the unique StudentId index at save (Concurrency.Conflict).
        if (await context.Wallets.AnyAsync(existing => existing.StudentId == wallet.StudentId, cancellationToken))
        {
            return WalletErrors.AlreadyExists(wallet.StudentId);
        }

        context.Wallets.Add(wallet);
        return wallet;
    }

    public async Task<Result<Wallet>> UpdateAsync(Wallet wallet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wallet);

        var entry = context.Entry(wallet);
        if (entry.State == EntityState.Detached &&
            !await context.Wallets.AnyAsync(existing => existing.Id == wallet.Id, cancellationToken))
        {
            return WalletErrors.NotFound(wallet.StudentId);
        }

        // A new ledger entry changes no column of the wallet itself: mark the row changed, so its Version is checked and
        // renewed on every save and two requests never both spend the same money (D14, as EfOrderRepository).
        if (entry.State == EntityState.Unchanged)
        {
            entry.State = EntityState.Modified;
        }

        return wallet;
    }
}
