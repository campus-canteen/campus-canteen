using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Api.Features.Wallets.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Wallets.PayOutWallet;

/// <summary>
/// Counter staff pay a student's whole balance out in cash, leaving the wallet at zero (D66, before an account is deleted,
/// D68): the email's shape first, then the student by email, then the payout. A student with no wallet, or an empty one,
/// is <c>Wallet.Empty</c>. One save; a lost race (an order spending from the same wallet) is retried once (R5, D1). The audit
/// log keeps the amount paid out (R45).
/// </summary>
public sealed class PayOutWalletHandler(
    IAccountRepository accounts,
    IWalletRepository wallets,
    INotificationRepository notifications,
    AuditTrail audit,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<PayOutWalletCommand, PayOutWalletResponse>
{
    public async Task<Result<PayOutWalletResponse>> HandleAsync(PayOutWalletCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var email = Account.CheckEmail(command.Email);
        if (email.IsFailure)
        {
            return email.Error;
        }

        var result = await TryPayOutAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        unitOfWork.Reset();
        return await TryPayOutAsync(command, cancellationToken);
    }

    private async Task<Result<PayOutWalletResponse>> TryPayOutAsync(PayOutWalletCommand command, CancellationToken cancellationToken)
    {
        var student = await WalletStudent.FindAsync(accounts, command.Email!, cancellationToken);
        if (student.IsFailure)
        {
            return student.Error;
        }

        var wallet = await wallets.GetByStudentIdAsync(student.Value.Id, cancellationToken);
        if (wallet.IsFailure)
        {
            // No wallet holds nothing, as an empty one (D66).
            return WalletErrors.Empty;
        }

        var amount = wallet.Value.Balance;
        var now = clock.UtcNow;
        var paidOut = wallet.Value.PayOut(command.ByAccountId, now);
        if (paidOut.IsFailure)
        {
            return paidOut.Error;
        }

        var stored = await wallets.UpdateAsync(wallet.Value, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error;
        }

        // R39: the student is told in the same save.
        await notifications.AddAsync([Notification.CounterPayOut(student.Value.Id, amount, now)], cancellationToken);
        await audit.RecordAsync(
            new NewAuditEntry(command.ByAccountId, AuditAction.WalletPaidOut, student.Value.Id) { Amount = amount },
            cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? PayOutWalletResponse.From(student.Value, wallet.Value) : saved.Error;
    }
}
