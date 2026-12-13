using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Wallets.Shared;

/// <summary>
/// How the counter finds the student whose wallet it pays into or out of (D66): by email, exact once normalised, as
/// accounts are. Only a student has a wallet: an unknown email and a staff or administrator account are both
/// <c>Account.NotFound</c> (404), so staff can never top up a staff account.
/// </summary>
internal static class WalletStudent
{
    public static async Task<Result<Account>> FindAsync(IAccountRepository accounts, string email, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByEmailAsync(email, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        return account.Value.Role == AccountRole.Student ? account.Value : AccountErrors.EmailNotFound;
    }
}
