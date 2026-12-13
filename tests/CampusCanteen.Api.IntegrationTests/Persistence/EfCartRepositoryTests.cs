using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfCartRepository"/> on its own (teacher's review MIN-01, step F7): every method against the migrated
/// in-memory SQLite, the lines kept as JSON, the time read back as UTC, the unique (student, date) index (D60, R28).
/// </summary>
public sealed class EfCartRepositoryTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime SavedAtUtc = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly CanteenApiFactory _factory = new();
    private Guid _student;

    public async Task InitializeAsync() => _student = (await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student)).Id;

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_ANewCart_When_AddingAndSaving_Then_ItIsReadBackWithItsLinesWindowAndUtcTime()
    {
        var dish = Guid.CreateVersion7();
        var cart = Cart(Monday, dish, 2);

        var added = await InRepositoryAsync(async (carts, db) =>
        {
            var result = await carts.AddAsync(cart);
            await db.SaveChangesAsync();
            return result;
        });

        added.Value.Should().BeSameAs(cart);
        var stored = (await InRepositoryAsync((carts, _) => carts.GetAsync(_student, Monday))).Value;
        stored.Lines.Should().Equal(new CartLine(dish, 2));
        stored.PickupStart.Should().Be(new TimeOnly(12, 0));
        stored.UpdatedAtUtc.Should().Be(SavedAtUtc);
        stored.UpdatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ACartForTheStudentAndDate_When_AddingASecondOne_Then_TheSaveIsAConcurrencyConflict()
    {
        await StoredAsync(Cart(Monday, Guid.CreateVersion7(), 1));

        var saved = await InRepositoryAsync(async (carts, db) =>
        {
            await carts.AddAsync(Cart(Monday, Guid.CreateVersion7(), 2));
            return await new EfUnitOfWork(db).SaveChangesAsync();
        });

        saved.Error.Should().Be(ConcurrencyErrors.Conflict);
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_NoCartForTheDate_When_Getting_Then_ReturnsNotFound()
    {
        await StoredAsync(Cart(Monday, Guid.CreateVersion7(), 1));

        var result = await InRepositoryAsync((carts, _) => carts.GetAsync(_student, Monday.AddDays(1)));

        result.Error.Code.Should().Be("Cart.NotFound");
    }

    [Fact]
    public async Task Given_ATrackedCart_When_ReplacingUpdatingAndSaving_Then_TheNewLinesAreStored()
    {
        await StoredAsync(Cart(Monday, Guid.CreateVersion7(), 1));
        var other = Guid.CreateVersion7();

        var updated = await InRepositoryAsync(async (carts, db) =>
        {
            var tracked = (await carts.GetAsync(_student, Monday)).Value;
            tracked.Replace([new CartLine(other, 2)], null, SavedAtUtc.AddMinutes(5));
            var result = await carts.UpdateAsync(tracked);
            await db.SaveChangesAsync();
            return result;
        });

        updated.IsSuccess.Should().BeTrue();
        var stored = (await InRepositoryAsync((carts, _) => carts.GetAsync(_student, Monday))).Value;
        stored.Lines.Should().Equal(new CartLine(other, 2));
        stored.PickupStart.Should().BeNull();
    }

    [Fact]
    public async Task Given_ACartReadInAnotherScope_When_UpdatingAndSaving_Then_ItIsAttachedAndStored()
    {
        var cart = await StoredAsync(Cart(Monday, Guid.CreateVersion7(), 1));
        var other = Guid.CreateVersion7();
        cart.Replace([new CartLine(other, 2)], new TimeOnly(12, 0), SavedAtUtc.AddMinutes(5));

        var updated = await InRepositoryAsync(async (carts, db) =>
        {
            var result = await carts.UpdateAsync(cart);
            await db.SaveChangesAsync();
            return result;
        });

        updated.Value.Should().BeSameAs(cart);
        (await InRepositoryAsync((carts, _) => carts.GetAsync(_student, Monday))).Value.Lines.Should().Equal(new CartLine(other, 2));
    }

    [Fact]
    public async Task Given_ACartNeverStored_When_Updating_Then_ReturnsNotFound()
    {
        var cart = Cart(Monday, Guid.CreateVersion7(), 1);

        var updated = await InRepositoryAsync((carts, _) => carts.UpdateAsync(cart));

        updated.Error.Code.Should().Be("Cart.NotFound");
    }

    [Fact]
    public async Task Given_ACartForTheDate_When_RemovingAndSaving_Then_OnlyThatCartIsGone()
    {
        await StoredAsync(Cart(Monday, Guid.CreateVersion7(), 1), Cart(Monday.AddDays(1), Guid.CreateVersion7(), 1));

        await InRepositoryAsync(async (carts, db) =>
        {
            await carts.RemoveAsync(_student, Monday);
            return await db.SaveChangesAsync();
        });

        (await _factory.InDatabaseAsync(db => db.Carts.Select(cart => cart.MenuDate).ToListAsync())).Should().Equal(Monday.AddDays(1));
    }

    [Fact]
    public async Task Given_NoCartForTheDate_When_Removing_Then_NothingChanges()
    {
        await StoredAsync(Cart(Monday.AddDays(1), Guid.CreateVersion7(), 1));

        var removed = await InRepositoryAsync(async (carts, db) =>
        {
            await carts.RemoveAsync(_student, Monday);
            return await db.SaveChangesAsync();
        });

        removed.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_CartsBeforeOnAndAfterToday_When_RemovingThoseBeforeAndSaving_Then_TodayAndLaterStay()
    {
        var otherStudent = (await _factory.AddAccountAsync("ion@info.uaic.ro", AccountRole.Student)).Id;
        await StoredAsync(
            Cart(Monday.AddDays(-2), Guid.CreateVersion7(), 1),
            Cart(Monday.AddDays(-1), Guid.CreateVersion7(), 1),
            Cart(Monday, Guid.CreateVersion7(), 1),
            Cart(Monday.AddDays(1), Guid.CreateVersion7(), 1),
            Cart(Monday.AddDays(-1), Guid.CreateVersion7(), 1, otherStudent));

        await InRepositoryAsync(async (carts, db) =>
        {
            await carts.RemoveBeforeAsync(_student, Monday);
            return await db.SaveChangesAsync();
        });

        var left = await _factory.InDatabaseAsync(db => db.Carts.AsNoTracking().Select(cart => new { cart.StudentId, cart.MenuDate }).ToListAsync());
        left.Should().BeEquivalentTo(
        [
            new { StudentId = _student, MenuDate = Monday },
            new { StudentId = _student, MenuDate = Monday.AddDays(1) },
            new { StudentId = otherStudent, MenuDate = Monday.AddDays(-1) },
        ]);
    }

    public void Dispose() => _factory.Dispose();

    private Cart Cart(DateOnly date, Guid dish, int quantity, Guid? student = null) =>
        Domain.Carts.Cart.Create(student ?? _student, date, new TimeOnly(12, 0), [new CartLine(dish, quantity)], SavedAtUtc).Value;

    private Task<T> InRepositoryAsync<T>(Func<EfCartRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfCartRepository(db), db));

    private async Task<Cart> StoredAsync(params Cart[] carts)
    {
        await _factory.InDatabaseAsync(db =>
        {
            db.Carts.AddRange(carts);
            return db.SaveChangesAsync();
        });
        return carts[0];
    }
}
