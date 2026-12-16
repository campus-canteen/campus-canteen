using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Accounts.DeleteMyAccount;

/// <summary>
/// A student deletes their own account (R37, D68). The current password first (<c>Account.CurrentPasswordWrong</c>, 422;
/// a wrong one counts as a wrong sign-in for the email, and while the email is locked nothing is checked, R30),
/// then the refusals: an order still to collect (<c>Placed</c>, today or later) and money left in the wallet, both 409.
/// Then the account is removed in one save, its cart and password reset with it; orders, ratings and the ledger keep
/// the id of an account that no longer exists, so they lead to no one (anonymised) and reports stay true. A wallet that
/// exists is marked too, so a top-up racing this request fails on the wallet's <c>Version</c> instead of landing in a
/// wallet nobody owns.
/// </summary>
public sealed class DeleteMyAccountHandler(
    IAccountRepository accounts,
    IOrderRepository orders,
    IWalletRepository wallets,
    IPasswordHasher hasher,
    CanteenClock clock,
    IUnitOfWork unitOfWork,
    ISignInThrottle throttle) : ICommandHandler<DeleteMyAccountCommand>
{
    public async Task<Result> HandleAsync(DeleteMyAccountCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // The session check has just read this account; it is gone only if deleted in between (404).
        var account = await accounts.GetByIdAsync(command.StudentId, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        if (throttle.LockedFor(account.Value.Email) is { } wait)
        {
            return AccountErrors.TooManySignIns(wait);
        }

        if (string.IsNullOrEmpty(command.Password) || !hasher.Verify(account.Value.PasswordHash, command.Password))
        {
            throttle.Failed(account.Value.Email);
            return AccountErrors.CurrentPasswordWrong;
        }

        if (await orders.HasOrderToCollectAsync(command.StudentId, clock.Today, cancellationToken))
        {
            return AccountErrors.HasOrderToCollect;
        }

        var wallet = await wallets.GetByStudentIdAsync(command.StudentId, cancellationToken);
        if (wallet.IsSuccess && wallet.Value.Balance > 0)
        {
            return AccountErrors.WalletNotEmpty;
        }

        return await RemoveAsync(account.Value, wallet.IsSuccess ? wallet.Value : null, cancellationToken);
    }

    private async Task<Result> RemoveAsync(Account account, Wallet? wallet, CancellationToken cancellationToken)
    {
        if (wallet is not null)
        {
            var marked = await wallets.UpdateAsync(wallet, cancellationToken);
            if (marked.IsFailure)
            {
                return marked.Error;
            }
        }

        var removed = await accounts.RemoveAsync(account, cancellationToken);
        if (removed.IsFailure)
        {
            return removed.Error;
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
