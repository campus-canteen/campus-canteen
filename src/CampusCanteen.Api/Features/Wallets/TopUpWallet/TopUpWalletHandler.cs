using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Api.Features.Wallets.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Wallets.TopUpWallet;

/// <summary>
/// Counter staff credit cash to a student's wallet (D66): the request first (the email's shape, then 1 to 500 RON), then
/// the student by email, then the top-up, which opens the student's first wallet if there is none. One save; a lost race
/// (an order spending from the same wallet, or a first wallet opened meanwhile) is retried once (R5, D1). The audit log keeps
/// the amount (R45).
/// </summary>
public sealed class TopUpWalletHandler(
    IAccountRepository accounts,
    IWalletRepository wallets,
    INotificationRepository notifications,
    AuditTrail audit,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<TopUpWalletCommand, TopUpWalletResponse>
{
    public async Task<Result<TopUpWalletResponse>> HandleAsync(TopUpWalletCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var email = Account.CheckEmail(command.Email);
        if (email.IsFailure)
        {
            return email.Error;
        }

        var amount = TopUpRange.Counter.Check(command.Amount);
        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var result = await TryTopUpAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        unitOfWork.Reset();
        return await TryTopUpAsync(command, cancellationToken);
    }

    private async Task<Result<TopUpWalletResponse>> TryTopUpAsync(TopUpWalletCommand command, CancellationToken cancellationToken)
    {
        var student = await WalletStudent.FindAsync(accounts, command.Email!, cancellationToken);
        if (student.IsFailure)
        {
            return student.Error;
        }

        var found = await wallets.GetByStudentIdAsync(student.Value.Id, cancellationToken);
        var wallet = found.IsSuccess ? found.Value : Wallet.Open(student.Value.Id);

        var now = clock.UtcNow;

        // TopUpRange.Counter checked the amount (above zero) and the reference is never blank, so the top-up cannot fail.
        // The reference is not an entity id: it only keeps this entry unique in the ledger.
        _ = wallet.TopUp(command.Amount!.Value, $"counter:{Guid.CreateVersion7()}", command.ByAccountId, now);

        var stored = found.IsSuccess
            ? await wallets.UpdateAsync(wallet, cancellationToken)
            : await wallets.AddAsync(wallet, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error;
        }

        // R39: the student is told in the same save.
        await notifications.AddAsync([Notification.CounterTopUp(student.Value.Id, command.Amount.Value, now)], cancellationToken);
        await audit.RecordAsync(
            new NewAuditEntry(command.ByAccountId, AuditAction.WalletToppedUp, student.Value.Id) { Amount = command.Amount },
            cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? TopUpWalletResponse.From(student.Value, wallet) : saved.Error;
    }
}
