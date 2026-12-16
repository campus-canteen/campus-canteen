using CampusCanteen.Api.Common.Notifications;
using CampusCanteen.Api.Features.Notifications.RunNotifications;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Notifications.RunNotifications;

public sealed class RunNotificationsHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly FakeNotificationRepository _notifications = new();
    private readonly FakeEmailSender _emails = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 1)]
    [InlineData(29, 1)]
    [InlineData(30, 0)]
    [Trait("Rule", "R42")]
    public async Task Given_AStudentToRemind_When_RunningAroundTheLead_Then_RemindsOnlyBetweenTheLeadAndTheCutoff(int minutesAfter0930, int reminded)
    {
        _clock.Advance(TimeSpan.FromMinutes(minutesAfter0930));
        _notifications.ToRemind[Monday] = [_student.Id];

        var result = await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        result.Value.Reminded.Should().Be(reminded);
        _notifications.Notifications.Count(n => n.Kind == NotificationKind.CutoffReminder).Should().Be(reminded);
    }

    [Fact]
    [Trait("Rule", "R42")]
    public async Task Given_AStudentToRemind_When_Reminding_Then_SavesTheReminderOfTodayAtOnce()
    {
        _notifications.ToRemind[Monday] = [_student.Id];

        await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        _notifications.Notifications.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            AccountId = _student.Id,
            Kind = NotificationKind.CutoffReminder,
            MenuDate = (DateOnly?)Monday,
            CreatedAtUtc = _clock.GetUtcNow().UtcDateTime,
        });
        _unitOfWork.SaveCount.Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R42")]
    public async Task Given_NobodyToRemind_When_Running_Then_SavesNothing()
    {
        var result = await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        result.Value.Should().Be(RunNotificationsOutcome.Nothing);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R42")]
    public async Task Given_AnotherRunRemindedFirst_When_TheSaveConflicts_Then_ForgetsTheseAndRemindsNobody()
    {
        _notifications.ToRemind[Monday] = [_student.Id];
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        _unitOfWork.OnReset = _notifications.Clear;

        var result = await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        result.Value.Reminded.Should().Be(0);
        _unitOfWork.ResetCount.Should().Be(1);
        _notifications.Notifications.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_AKindTheStudentChose_When_Running_Then_SendsItInTheirLanguageAndSavesItSent()
    {
        _student.ChangeProfile(new ProfileChange(null, "ro", null, NotificationKind.TopUpCredited));
        var notification = Notification.TopUpCredited(_student.Id, 50m, _clock.GetUtcNow().UtcDateTime);
        await _notifications.AddAsync([notification]);

        var result = await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        result.Value.Should().Be(new RunNotificationsOutcome(0, 1, 0, 0));
        notification.EmailState.Should().Be(NotificationEmailState.Sent);
        _emails.Sent.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            To = "ana@info.uaic.ro",
            Subject = "50,00 RON adăugați în portofelul tău CampusCanteen",
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_AKindTheStudentDidNotChoose_When_Running_Then_SendsNothingAndMarksItNotWanted()
    {
        _student.ChangeProfile(new ProfileChange(null, null, null, NotificationKind.DishBack));
        var notification = Notification.TopUpCredited(_student.Id, 50m, _clock.GetUtcNow().UtcDateTime);
        await _notifications.AddAsync([notification]);

        var result = await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        result.Value.NotWanted.Should().Be(1);
        notification.EmailState.Should().Be(NotificationEmailState.NotWanted);
        _emails.Sent.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_ADeactivatedStudent_When_Running_Then_SendsNothing()
    {
        var deactivated = AccountBuilder.Deactivated("dan@info.uaic.ro", AccountRole.Student);
        var notification = Notification.TopUpCredited(deactivated.Id, 50m, _clock.GetUtcNow().UtcDateTime);
        await _notifications.AddAsync([notification]);

        await Handler(deactivated).HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        notification.EmailState.Should().Be(NotificationEmailState.NotWanted);
        _emails.Sent.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_AnAccountNoLongerThere_When_Running_Then_SendsNothing()
    {
        var notification = Notification.TopUpCredited(Guid.CreateVersion7(), 50m, _clock.GetUtcNow().UtcDateTime);
        await _notifications.AddAsync([notification]);

        await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        notification.EmailState.Should().Be(NotificationEmailState.NotWanted);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_ASendThatFails_When_Running_Then_CountsAnAttemptAndKeepsItPending()
    {
        var notification = await WantedAsync();
        _emails.NextError = EmailErrors.SendFailed;

        var result = await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        result.Value.Failed.Should().Be(1);
        notification.EmailState.Should().Be(NotificationEmailState.Pending);
        notification.EmailAttempts.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_TheLastAttemptFails_When_Running_Then_GivesTheEmailUp()
    {
        var notification = await WantedAsync();
        _emails.NextError = EmailErrors.SendFailed;

        await Handler(maxAttempts: 1).HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        notification.EmailState.Should().Be(NotificationEmailState.Failed);
    }

    [Fact]
    public async Task Given_MorePendingThanOneRunTakes_When_Running_Then_SendsTheOldestOnly()
    {
        _student.ChangeProfile(new ProfileChange(null, null, null, NotificationKindList.All));
        var oldest = Notification.TopUpCredited(_student.Id, 10m, _clock.GetUtcNow().UtcDateTime);
        var newest = Notification.TopUpCredited(_student.Id, 20m, _clock.GetUtcNow().UtcDateTime.AddMinutes(1));
        await _notifications.AddAsync([newest, oldest]);

        await Handler(emailsPerTick: 1).HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        oldest.EmailState.Should().Be(NotificationEmailState.Sent);
        newest.EmailState.Should().Be(NotificationEmailState.Pending);
    }

    [Fact]
    public async Task Given_TheSaveLostARace_When_Sending_Then_ForgetsWhatWasMarked()
    {
        await WantedAsync();
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler().HandleAsync(new RunNotificationsCommand(), CancellationToken.None);

        result.Value.Sent.Should().Be(1);
        _unitOfWork.ResetCount.Should().Be(1);
    }

    private async Task<Notification> WantedAsync()
    {
        _student.ChangeProfile(new ProfileChange(null, null, null, NotificationKind.TopUpCredited));
        var notification = Notification.TopUpCredited(_student.Id, 50m, _clock.GetUtcNow().UtcDateTime);
        await _notifications.AddAsync([notification]);
        return notification;
    }

    private RunNotificationsHandler Handler(Account? other = null, int maxAttempts = 3, int emailsPerTick = 20) => new(
        _notifications,
        new FakeAccountRepository([.. new[] { _student, other }.OfType<Account>()]),
        _emails,
        _unitOfWork,
        _clock.ToCanteenClock(),
        Options.Create(new NotificationOptions { MaxEmailAttempts = maxAttempts, EmailsPerTick = emailsPerTick }));
}
