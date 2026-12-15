using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.SeedAccounts;

/// <summary>
/// Makes the configured accounts that do not exist yet, and returns how many it made. An email that already has an
/// account keeps that account, which takes the configured password when its own no longer matches and the configured
/// TOTP secret (D69, F8: the development accounts follow the credentials generated on each machine, so a database made
/// before keeps working); either change ends its sessions, and a restart with the same file changes nothing. An entry
/// the domain refuses fails the whole seed and nothing is saved.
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

            // The repository fails a lookup only when no account has the email (R15): then the entry is made.
            var existing = await accounts.GetByEmailAsync(seed.Email!, cancellationToken);
            var seeded = existing.IsSuccess
                ? await FollowAsync(existing.Value, seed, cancellationToken)
                : await MakeAsync(seed, cancellationToken);
            if (seeded.IsFailure)
            {
                return seeded.Error;
            }

            made += seeded.Value ? 1 : 0;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? made : saved.Error;
    }

    /// <summary>Makes the entry's account; <c>true</c> when it was made.</summary>
    private async Task<Result<bool>> MakeAsync(SeedAccount seed, CancellationToken cancellationToken)
    {
        // Create can still refuse the TOTP secret (R17): an administrator without a valid one, or another role with one.
        var account = Account.Create(seed.Email, seed.Name, hasher.Hash(seed.Password!), seed.Role, seed.TotpSecret);
        if (account.IsFailure)
        {
            return account.Error;
        }

        var added = await accounts.AddAsync(account.Value, cancellationToken);
        return added.IsSuccess ? true : added.Error;
    }

    /// <summary>
    /// Brings the existing account in line with its entry: the password when it no longer matches, the TOTP secret (R17
    /// checked again). Marked to be saved only when something changed; <c>false</c>, since nothing was made.
    /// </summary>
    private async Task<Result<bool>> FollowAsync(Account account, SeedAccount seed, CancellationToken cancellationToken)
    {
        var stamp = account.SecurityStamp;
        if (!hasher.Verify(account.PasswordHash, seed.Password!))
        {
            account.SetPassword(hasher.Hash(seed.Password!));
        }

        var secret = account.ReplaceTotpSecret(seed.TotpSecret);
        if (secret.IsFailure)
        {
            return secret.Error;
        }

        if (account.SecurityStamp == stamp)
        {
            return false;
        }

        var updated = await accounts.UpdateAsync(account, cancellationToken);
        return updated.IsSuccess ? false : updated.Error;
    }
}
