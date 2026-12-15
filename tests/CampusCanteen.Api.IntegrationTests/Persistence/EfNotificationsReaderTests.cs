using CampusCanteen.Domain.Notifications;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary><see cref="EfNotificationsReader"/> on its own (D70): newest first, paged, the two counts, 3 round trips.</summary>
public sealed class EfNotificationsReaderTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();
    private Guid _student;

    public async Task InitializeAsync() => _student = (await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student)).Id;

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_NoNotification_When_Reading_Then_ReturnsAnEmptyPageIn3Reads()
    {
        var (page, commands) = await _factory.ReadAsync(db => new EfNotificationsReader(db).GetAsync(_student, 0, 20));

        page.Items.Should().BeEmpty();
        page.Total.Should().Be(0);
        page.Unread.Should().Be(0);
        commands.Should().Be(3);
    }

    [Fact]
    public async Task Given_ThreeOfTheStudentAndOneOfAnother_When_ReadingTheSecondPage_Then_ReturnsTheOldestWithTheCounts()
    {
        var other = (await _factory.AddAccountAsync("dan@info.uaic.ro", AccountRole.Student)).Id;
        var oldest = Notification.TopUpCredited(_student, 10m, Now);
        var read = Notification.CutoffReminder(_student, Monday, Now.AddMinutes(1));
        read.MarkRead(Now.AddMinutes(2));
        var dish = Guid.CreateVersion7();
        var newest = Notification.DishBack(_student, Monday, dish, "Ciorbă", Now.AddMinutes(3));
        await _factory.InDatabaseAsync(db =>
        {
            db.Notifications.AddRange(oldest, read, newest, Notification.TopUpCredited(other, 5m, Now));
            return db.SaveChangesAsync();
        });

        var (first, _) = await _factory.ReadAsync(db => new EfNotificationsReader(db).GetAsync(_student, 0, 2));
        var (second, _) = await _factory.ReadAsync(db => new EfNotificationsReader(db).GetAsync(_student, 2, 2));

        first.Items.Select(n => n.Id).Should().Equal(newest.Id, read.Id);
        first.Items[0].Details.Should().Be(new NotificationDetails(Monday, dish, "Ciorbă", null, null));
        first.Items[1].ReadAtUtc.Should().Be(Now.AddMinutes(2));
        second.Items.Should().ContainSingle().Which.Details.Amount.Should().Be(10m);
        second.Total.Should().Be(3);
        second.Unread.Should().Be(2);
    }

    public void Dispose() => _factory.Dispose();
}
