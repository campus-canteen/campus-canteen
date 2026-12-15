using System.Diagnostics.CodeAnalysis;

using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Notifications.RunNotifications;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Common.Notifications;

/// <summary>
/// The background service of D70: runs <see cref="RunNotificationsHandler"/> at start and then every
/// <c>Notifications:TickSeconds</c>, on the app's <see cref="TimeProvider"/>, each run in its own scope (its own
/// <c>DbContext</c>). It holds no rule: the reminder (R42) and the emails (R40) are the handler's. A run that throws is
/// logged and the next one runs, so one bad notification never stops the others or the host.
/// </summary>
public sealed partial class NotificationDispatcher(
    IServiceScopeFactory scopes,
    TimeProvider timeProvider,
    IOptions<NotificationOptions> options,
    ILogger<NotificationDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.DispatcherEnabled)
        {
            LogDisabled(logger);
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.TickSeconds), timeProvider);
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A host loop: a run that throws is a bug to log, and the next run must still come.")]
    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<RunNotificationsCommand, RunNotificationsOutcome>>();
            var outcome = (await handler.HandleAsync(new RunNotificationsCommand(), stoppingToken)).Value;
            if (outcome != RunNotificationsOutcome.Nothing)
            {
                LogRun(logger, outcome.Reminded, outcome.Sent, outcome.NotWanted, outcome.Failed);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailed(logger, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Notifications' background service is off (Notifications:DispatcherEnabled).")]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Notifications: {Reminded} reminded, {Sent} emails sent, {NotWanted} not wanted, {Failed} failed this run.")]
    private static partial void LogRun(ILogger logger, int reminded, int sent, int notWanted, int failed);

    [LoggerMessage(Level = LogLevel.Error, Message = "A run of the notifications' background service failed; the next one runs as usual.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
