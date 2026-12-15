using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;

/// <summary>
/// The only way a card payment reaches a wallet (D67): an event the provider signed, saying a checkout this API opened is
/// paid. It credits the student once per checkout, opening the first wallet if there is none, in one save. A lost race (an
/// order spending from the wallet, or the same event delivered twice at once) is retried once (R5, D1); a second one is a
/// 409, and the provider sends the event again later.
/// </summary>
public sealed partial class ConfirmCardTopUpHandler(
    IPaymentProvider payments,
    IAccountRepository accounts,
    IWalletRepository wallets,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    ILogger<ConfirmCardTopUpHandler> logger) : ICommandHandler<ConfirmCardTopUpCommand, ConfirmCardTopUpResponse>
{
    public async Task<Result<ConfirmCardTopUpResponse>> HandleAsync(ConfirmCardTopUpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var read = payments.ReadEvent(command.Payload, command.Signature);
        if (read.IsFailure)
        {
            return read.Error;
        }

        if (read.Value.TopUp is not { } paid)
        {
            return ConfirmCardTopUpResponse.Ignored;
        }

        var result = await TryCreditAsync(paid, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        unitOfWork.Reset();
        return await TryCreditAsync(paid, cancellationToken);
    }

    private async Task<Result<ConfirmCardTopUpResponse>> TryCreditAsync(PaidTopUp paid, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(paid.StudentId, cancellationToken);
        if (account.IsFailure || account.Value.Role != AccountRole.Student)
        {
            // Paid, but there is nobody to credit, now or on a later delivery: said in the log, never retried.
            LogNoStudent(logger, paid.SessionId, paid.StudentId);
            return ConfirmCardTopUpResponse.Ignored;
        }

        var found = await wallets.GetByStudentIdAsync(paid.StudentId, cancellationToken);
        var wallet = found.IsSuccess ? found.Value : Wallet.Open(paid.StudentId);

        var now = clock.UtcNow;
        var credited = wallet.TopUpByCard(paid.Amount, paid.SessionId, now);
        if (credited.IsFailure)
        {
            return credited.Error.Code == WalletErrors.CardTopUpAlreadyCredited.Code
                ? ConfirmCardTopUpResponse.AlreadyCredited
                : credited.Error;
        }

        var stored = found.IsSuccess
            ? await wallets.UpdateAsync(wallet, cancellationToken)
            : await wallets.AddAsync(wallet, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error;
        }

        // D70: the student is told in the same save; a checkout credited before is told nothing again.
        await notifications.AddAsync([Notification.TopUpCredited(paid.StudentId, paid.Amount, now)], cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? ConfirmCardTopUpResponse.Credited : saved.Error;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Checkout {SessionId} is paid but no student {StudentId} exists: nothing was credited (D67).")]
    private static partial void LogNoStudent(ILogger logger, string sessionId, Guid studentId);
}
