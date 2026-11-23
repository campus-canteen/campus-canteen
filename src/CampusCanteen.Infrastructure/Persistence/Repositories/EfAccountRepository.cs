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
}
