using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.SeedAccounts;

/// <summary>
/// Makes the configured accounts that do not exist yet, and returns how many it made. An email that already has an
/// account is left as it is (its password too), so a restart changes nothing. An entry the domain refuses fails the
/// whole seed and nothing is saved.
/// </summary>
public sealed class SeedAccountsHandler(IAccountRepository accounts, IPasswordHasher hasher, IUnitOfWork unitOfWork)
    : ICommandHandler<SeedAccountsCommand, int>
{
    public async Task<Result<int>> HandleAsync(SeedAccountsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var made = 0;
        foreach (var seed in command.Accounts)
        {
            var valid = Account.CanCreate(seed.Email, seed.Name, seed.Password);
            if (valid.IsFailure)
            {
                return valid.Error;
            }

            if (await accounts.ExistsWithEmailAsync(seed.Email!, cancellationToken))
            {
                continue;
            }

            // Create can still refuse the TOTP secret (R17): an administrator without a valid one, or another role with one.
            var account = Account.Create(seed.Email, seed.Name, hasher.Hash(seed.Password!), seed.Role, seed.TotpSecret);
            if (account.IsFailure)
            {
                return account.Error;
            }

            var added = await accounts.AddAsync(account.Value, cancellationToken);
            if (added.IsFailure)
            {
                return added.Error;
            }

            made++;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? made : saved.Error;
    }
}
