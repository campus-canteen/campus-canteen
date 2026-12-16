using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Notifications;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Notifications.RunNotifications;

/// <summary>
/// One run of the background service (D70), the only work done outside a request. First R42: within the reminder's lead
/// before today's cutoff, a <c>CutoffReminder</c> for each student it applies to, saved at once; a reminder another run
/// saved first conflicts on the one-a-day index, and this run reminds nobody. Then R40: the oldest pending emails, each
/// read against the account's choice <b>now</b> (a deleted or deactivated account, or a kind not chosen, is not wanted),
/// sent in the account's language, and the outcome saved in one save after the batch. A send that fails is tried again
/// in a later run, up to <c>MaxEmailAttempts</c>. Sending comes before that save, so a save lost to a race (the account
/// deleted meanwhile) may send an email twice, never lose one.
/// </summary>
public sealed class RunNotificationsHandler(
    INotificationRepository notifications,
    IAccountRepository accounts,
    IEmailSender emails,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    IOptions<NotificationOptions> options) : ICommandHandler<RunNotificationsCommand, RunNotificationsOutcome>
{
    private readonly NotificationOptions _options = options.Value;

    public async Task<Result<RunNotificationsOutcome>> HandleAsync(RunNotificationsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var reminded = await RemindAsync(cancellationToken);
        var sent = await SendEmailsAsync(cancellationToken);
        return sent with { Reminded = reminded };
    }

    /// <summary>R42: the reminders of today, once, only between the lead and the cutoff.</summary>
    private async Task<int> RemindAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var today = clock.Today;
        var cutoff = clock.CutoffUtc(today);
        if (now < cutoff.AddMinutes(-_options.ReminderLeadMinutes) || now >= cutoff)
        {
            return 0;
        }

        var students = await notifications.GetStudentsToRemindAsync(today, cancellationToken);
        if (students.Count == 0)
        {
            return 0;
        }

        await notifications.AddAsync([.. students.Select(student => Notification.CutoffReminder(student, today, now))], cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsSuccess)
        {
            return students.Count;
        }

        // Another run reminded one of them first (the one-a-day index): forget these, the next run finds who is left.
        unitOfWork.Reset();
        return 0;
    }

    private async Task<RunNotificationsOutcome> SendEmailsAsync(CancellationToken cancellationToken)
    {
        var pending = await notifications.GetPendingEmailsAsync(_options.EmailsPerTick, cancellationToken);
        if (pending.Count == 0)
        {
            return RunNotificationsOutcome.Nothing;
        }

        var outcome = RunNotificationsOutcome.Nothing;
        foreach (var notification in pending)
        {
            outcome = Count(outcome, await SendAsync(notification, cancellationToken));
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
        {
            // Lost to a race: what was marked is forgotten, and the next run reads those still pending again.
            unitOfWork.Reset();
        }

        return outcome;
    }

    private async Task<NotificationEmailState> SendAsync(Notification notification, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(notification.AccountId, cancellationToken);
        if (account.IsFailure || !account.Value.IsActive || !account.Value.WantsEmail(notification.Kind))
        {
            notification.EmailNotWanted();
            return NotificationEmailState.NotWanted;
        }

        var sent = await emails.SendAsync(NotificationEmail.Create(account.Value, notification, clock.OrderCutoffLocal), cancellationToken);
        if (sent.IsSuccess)
        {
            notification.EmailSent();
            return NotificationEmailState.Sent;
        }

        notification.EmailFailed(_options.MaxEmailAttempts);
        return NotificationEmailState.Failed;
    }

    private static RunNotificationsOutcome Count(RunNotificationsOutcome outcome, NotificationEmailState state) => state switch
    {
        NotificationEmailState.Sent => outcome with { Sent = outcome.Sent + 1 },
        NotificationEmailState.NotWanted => outcome with { NotWanted = outcome.NotWanted + 1 },
        _ => outcome with { Failed = outcome.Failed + 1 },
    };
}
