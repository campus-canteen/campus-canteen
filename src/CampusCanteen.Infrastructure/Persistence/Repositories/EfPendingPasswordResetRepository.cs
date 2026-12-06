using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>EF Core store of the password resets waiting for their code (R25). Same error contract as the interface (D13). It never saves.</summary>
public sealed class EfPendingPasswordResetRepository(CampusCanteenDbContext context) : IPendingPasswordResetRepository
{
    public async Task<Result<PendingPasswordReset>> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var reset = await context.PendingPasswordResets.FirstOrDefaultAsync(r => r.AccountId == accountId, cancellationToken);
        return reset is null ? AccountErrors.CodeWrong : reset;
    }

    public Task<Result<PendingPasswordReset>> AddAsync(PendingPasswordReset reset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reset);

        // The ids are new (D21), so only the account can clash: the unique index refuses it at save (Concurrency.Conflict).
        context.PendingPasswordResets.Add(reset);
        return Task.FromResult<Result<PendingPasswordReset>>(reset);
    }

    public async Task<Result<PendingPasswordReset>> UpdateAsync(
        PendingPasswordReset reset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reset);

        // Read tracked by GetByAccountIdAsync: saved as it is, its Version compared at save.
        if (context.Entry(reset).State != EntityState.Detached)
        {
            return reset;
        }

        if (!await context.PendingPasswordResets.AnyAsync(r => r.Id == reset.Id, cancellationToken))
        {
            return AccountErrors.CodeWrong;
        }

        context.PendingPasswordResets.Update(reset);
        return reset;
    }

    public async Task<Result> RemoveAsync(PendingPasswordReset reset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reset);

        if (context.Entry(reset).State == EntityState.Detached
            && !await context.PendingPasswordResets.AnyAsync(r => r.Id == reset.Id, cancellationToken))
        {
            return AccountErrors.CodeWrong;
        }

        context.PendingPasswordResets.Remove(reset);
        return Result.Success();
    }
}
