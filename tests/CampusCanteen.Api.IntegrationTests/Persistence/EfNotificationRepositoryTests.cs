using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfNotificationRepository"/> on its own (D70): every method against the migrated in-memory SQLite, the time
/// read back as UTC, one reminder per student and day, the cascade with the account.
/// </summary>
public sealed class EfNotificationRepositoryTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();
    private Guid _student;
    private Guid _other;

    public async Task InitializeAsync()
    {
        _student = (await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student)).Id;
        _other = (await _factory.AddAccountAsync("dan@info.uaic.ro", AccountRole.Student)).Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_NewNotifications_When_AddingAndSaving_Then_TheyAreStoredWithTheirValuesAndUtcTime()
    {
        var dish = Guid.CreateVersion7();

        await InRepositoryAsync(async (notifications, db) =>
        {
            await notifications.AddAsync([Notification.DishBack(_student, Monday, dish, "Ciorbă", Now), Notification.TopUpCredited(_student, 25.5m, Now)]);
            return await db.SaveChangesAsync();
        });

        var stored = await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().OrderBy(n => n.Kind).ToListAsync());
        stored.Should().HaveCount(2);
        stored[0].Should().BeEquivalentTo(new
        {
            AccountId = _student,
            Kind = NotificationKind.DishBack,
            MenuDate = (DateOnly?)Monday,
            MenuItemId = (Guid?)dish,
            DishName = "Ciorbă",
            EmailState = NotificationEmailState.Pending,
        });
        stored[1].Amount.Should().Be(25.5m);
        stored[0].CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Given_ReadAndUnreadOfTwoStudents_When_GettingAllUnread_Then_ReturnsOnlyTheStudentsUnreadTracked()
    {
        var unread = Notification.CutoffReminder(_student, Monday, Now);
        var read = Notification.TopUpCredited(_student, 10m, Now);
        read.MarkRead(Now);
        await StoredAsync(unread, read, Notification.TopUpCredited(_other, 10m, Now));

        var marked = await InRepositoryAsync(async (notifications, db) =>
        {
            var found = await notifications.GetUnreadAsync(_student, null);
            found.Single().MarkRead(Now.AddMinutes(1));
            await db.SaveChangesAsync();
            return found;
        });

        marked.Select(n => n.Id).Should().Equal(unread.Id);
        (await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().SingleAsync(n => n.Id == unread.Id))).ReadAtUtc
            .Should().Be(Now.AddMinutes(1));
    }

    [Fact]
    public async Task Given_Ids_When_GettingUnread_Then_ReturnsOnlyThoseOfTheStudent()
    {
        var first = Notification.CutoffReminder(_student, Monday, Now);
        var second = Notification.TopUpCredited(_student, 10m, Now);
        var someoneElses = Notification.TopUpCredited(_other, 10m, Now);
        await StoredAsync(first, second, someoneElses);

        var found = await InRepositoryAsync((notifications, _) => notifications.GetUnreadAsync(_student, [first.Id, someoneElses.Id]));

        found.Select(n => n.Id).Should().Equal(first.Id);
    }

    [Fact]
    public async Task Given_AnOrdersNoShow_When_RemovingForTheOrder_Then_RemovesOnlyThatKindOfThatOrder()
    {
        var order = Guid.CreateVersion7();
        var other = Notification.NoShowRecorded(_student, Guid.CreateVersion7(), Monday, null, Now);
        await StoredAsync(Notification.NoShowRecorded(_student, order, Monday, null, Now), other);

        await InRepositoryAsync(async (notifications, db) =>
        {
            await notifications.RemoveForOrderAsync(order, NotificationKind.NoShowRecorded);
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().Select(n => n.Id).ToListAsync())).Should().Equal(other.Id);
    }

    [Fact]
    public async Task Given_AReminderForTheDay_When_AddingASecond_Then_TheSaveIsAConcurrencyConflict()
    {
        await StoredAsync(Notification.CutoffReminder(_student, Monday, Now));

        var saved = await InRepositoryAsync(async (notifications, db) =>
        {
            await notifications.AddAsync([Notification.CutoffReminder(_student, Monday, Now)]);
            return await new EfUnitOfWork(db).SaveChangesAsync();
        });

        saved.Error.Should().Be(ConcurrencyErrors.Conflict);
        (await _factory.InDatabaseAsync(db => db.Notifications.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AStudentsNotifications_When_TheAccountIsRemoved_Then_TheyGoWithIt()
    {
        await StoredAsync(Notification.CutoffReminder(_student, Monday, Now), Notification.CutoffReminder(_other, Monday, Now));

        await _factory.InDatabaseAsync(async db =>
        {
            db.Accounts.Remove(await db.Accounts.SingleAsync(a => a.Id == _student));
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().Select(n => n.AccountId).ToListAsync())).Should().Equal(_other);
    }

    public void Dispose() => _factory.Dispose();

    private Task<T> InRepositoryAsync<T>(Func<EfNotificationRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfNotificationRepository(db), db));

    private Task<int> StoredAsync(params Notification[] notifications) => _factory.InDatabaseAsync(db =>
    {
        db.Notifications.AddRange(notifications);
        return db.SaveChangesAsync();
    });
}
