using CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Tests.Features.Notifications.MarkNotificationsRead;

[Trait("Rule", "R39")]
public sealed class MarkNotificationsReadHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Guid _student = Guid.CreateVersion7();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Given_SomeIds_When_Marking_Then_MarksOnlyThoseOfTheStudentAndSavesOnce()
    {
        var first = Reminder(_student);
        var second = Reminder(_student);
        var someoneElses = Reminder(Guid.CreateVersion7());
        var handler = CreateHandler(new FakeNotificationRepository(first, second, someoneElses));

        var result = await handler.HandleAsync(new(_student, [first.Id, someoneElses.Id], false), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        first.ReadAtUtc.Should().Be(_clock.GetUtcNow().UtcDateTime);
        second.IsRead.Should().BeFalse();
        someoneElses.IsRead.Should().BeFalse();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_All_When_Marking_Then_MarksEveryUnreadOneOfTheStudent()
    {
        var first = Reminder(_student);
        var second = Reminder(_student);
        var handler = CreateHandler(new FakeNotificationRepository(first, second));

        await handler.HandleAsync(new(_student, null, true), CancellationToken.None);

        first.IsRead.Should().BeTrue();
        second.IsRead.Should().BeTrue();
    }

    [Fact]
    public async Task Given_NothingUnread_When_Marking_Then_SucceedsWithoutSaving()
    {
        var handler = CreateHandler(new FakeNotificationRepository());

        var result = await handler.HandleAsync(new(_student, null, true), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [MemberData(nameof(NoTarget))]
    public async Task Given_NeitherIdsNorAll_When_Marking_Then_ReturnsReadTargetRequired(Guid[]? ids)
    {
        var handler = CreateHandler(new FakeNotificationRepository());

        var result = await handler.HandleAsync(new(_student, ids, false), CancellationToken.None);

        result.Error.Code.Should().Be("Notification.ReadTargetRequired");
    }

    public static TheoryData<Guid[]?> NoTarget() => new() { null, Array.Empty<Guid>() };

    private Notification Reminder(Guid student) => Notification.CutoffReminder(student, Monday, _clock.GetUtcNow().UtcDateTime);

    private MarkNotificationsReadHandler CreateHandler(FakeNotificationRepository notifications) =>
        new(notifications, _unitOfWork, _clock.ToCanteenClock());

    [Fact]
    public async Task Given_AllAndSomeIds_When_Marking_Then_MarksEveryUnreadOneNotOnlyThoseIds()
    {
        var first = Reminder(_student);
        var second = Reminder(_student);
        var handler = CreateHandler(new FakeNotificationRepository(first, second));

        await handler.HandleAsync(new(_student, [first.Id], true), CancellationToken.None);

        second.IsRead.Should().BeTrue();
    }
}
