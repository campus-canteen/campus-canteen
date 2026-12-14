using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>EF Core store of accounts. Same error contract as the interface (D13). It never saves: the unit of work does.</summary>
public sealed class EfAccountRepository(CampusCanteenDbContext context) : IAccountRepository
{
    public async Task<Result<Account>> AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (await context.Accounts.AnyAsync(a => a.Id == account.Id, cancellationToken))
        {
            return AccountErrors.DuplicateId(account.Id);
        }

        context.Accounts.Add(account);
        return account;
    }

    public async Task<Result<Account>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var account = await context.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        return account is null ? AccountErrors.NotFound(id) : account;
    }

    public async Task<Result<Account>> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = Account.NormalizeEmail(email);
        var account = await context.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Email == normalized, cancellationToken);
        return account is null ? AccountErrors.EmailNotFound : account;
    }

    public Task<bool> ExistsWithEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = Account.NormalizeEmail(email);
        return context.Accounts.AnyAsync(a => a.Email == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<Account>> GetStaffAsync(CancellationToken cancellationToken = default) =>
        await context.Accounts.AsNoTracking()
            .Where(a => a.Role == AccountRole.Manager || a.Role == AccountRole.CounterStaff)
            .OrderBy(a => a.Name)
            .ThenBy(a => a.Email)
            .ToListAsync(cancellationToken);

    public async Task<Result<Account>> UpdateAsync(Account account, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(account);

        // Accounts are read untracked (GetByIdAsync), so this attaches the changed one; a tracked one is saved as it is.
        if (context.Entry(account).State != EntityState.Detached)
        {
            return account;
        }

        if (!await context.Accounts.AnyAsync(a => a.Id == account.Id, cancellationToken))
        {
            return AccountErrors.NotFound(account.Id);
        }

        context.Accounts.Update(account);
        return account;
    }

    public async Task<Result> RemoveAsync(Account account, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (!await context.Accounts.AnyAsync(a => a.Id == account.Id, cancellationToken))
        {
            return AccountErrors.NotFound(account.Id);
        }

        // Read untracked: Remove attaches it as deleted. The cart and the password reset are not loaded; the database's
        // cascading foreign keys remove them in the same save.
        context.Accounts.Remove(account);
        return Result.Success();
    }
}
