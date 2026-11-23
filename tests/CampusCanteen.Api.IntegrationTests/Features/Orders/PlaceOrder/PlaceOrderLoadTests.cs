using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.DailyMenus;

using Xunit.Abstractions;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.PlaceOrder;

/// <summary>
/// The hard rule under load (README §9.3, step 2): <see cref="Students"/> students order the same dish at once while
/// only <see cref="Portions"/> portions exist. Whatever the interleaving, no portion is sold twice, every 201 has its
/// portion, its order row and its slot booking, and every refusal is a 409. Repeated 20 times on each setup Spike B kept.
/// </summary>
public sealed class PlaceOrderLoadTests(ITestOutputHelper output)
{
    private const int Portions = 5;
    private const int Students = 20;
    private static readonly DateOnly Monday = new(2026, 11, 2);

    /// <summary>
    /// The two setups Spike B kept (D29): a file in SQLite's default journal mode, as the API runs <c>canteen.db</c>,
    /// and a shared-cache in-memory database. WAL was dropped: one run in 20 returned a 500 (<c>database is locked</c>
    /// while a pooled connection closed).
    /// </summary>
    private static readonly Dictionary<string, Func<ParallelCanteenApiFactory>> Databases = new()
    {
        ["file (as canteen.db)"] = ParallelCanteenApiFactory.OnTemporaryFile,
        ["shared-cache memory"] = ParallelCanteenApiFactory.OnSharedCacheMemory,
    };

    public static TheoryData<string, int> Runs()
    {
        var runs = new TheoryData<string, int>();
        foreach (var database in Databases.Keys)
        {
            foreach (var run in Enumerable.Range(1, 20))
            {
                runs.Add(database, run);
            }
        }

        return runs;
    }

    [Theory]
    [MemberData(nameof(Runs))]
    [Trait("Rule", "R4")]
    [Trait("Rule", "R5")]
    public async Task Given_MoreStudentsThanPortions_When_AllOrderAtOnce_Then_NoPortionIsSoldTwiceAndEvery201HasItsPortion(string database, int run)
    {
        using var factory = Databases[database]();
        var manager = await factory.CreateClientAsAsync(AccountRole.Manager);
        var dish = await manager.CreateMenuItemAsync("Tomato soup");
        var menu = new PublishDailyMenuRequest(Monday, [new MenuEntryRequest(dish.Id, Portions)], [ApiClientExtensions.Noon(capacity: Students)]);
        (await manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, menu)).EnsureSuccessStatusCode();
        var students = await Task.WhenAll(Enumerable.Range(0, Students).Select(_ => factory.CreateStudentAsync()));

        var responses = await Task.WhenAll(students.Select(student =>
            student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Monday, dish.Id))));

        var created = responses.Count(response => response.StatusCode == HttpStatusCode.Created);
        var refusals = await Task.WhenAll(responses.Where(response => response.StatusCode != HttpStatusCode.Created).Select(response => response.ReadProblemCodeAsync()));
        output.WriteLine($"{database}, run {run}: {created} × 201, refusals {string.Join(", ", refusals.GroupBy(code => code).Select(group => $"{group.Count()} × {group.Key}"))}");
        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.Conflict);
        refusals.Should().OnlyContain(code => code == "DailyMenu.SoldOut" || code == "Concurrency.Conflict");
        created.Should().BeInRange(1, Portions);
        var entry = await factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SingleAsync());
        entry.PortionsLeft.Should().Be(Portions - created);
        (await factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(created);
        (await factory.InDatabaseAsync(db => db.Set<PickupSlot>().AsNoTracking().SingleAsync())).Booked.Should().Be(created);
    }
}
