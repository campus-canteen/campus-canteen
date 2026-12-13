using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure;
using CampusCanteen.Infrastructure.Persistence;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Tools.Tests;

/// <summary>
/// Seeds one SYNTHETIC week into a temporary SQLite file through the real tool and infrastructure, then reads the
/// ratings back (R31, D65). Fixed dates: the tool's own "today" is never used here.
/// </summary>
public sealed class SeederRatingsTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 16);

    private readonly List<string> _databases = [];

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_ASeededWeek_When_ReadingTheRatings_Then_EachIsOnAPickedUpOrderAndEachDishIsLikedAboutItsShare()
    {
        var database = NewDatabase();

        var summary = await SeedAsync(database, SyntheticRatings.StreamFor(42));

        await using var context = Context(database);
        var rows = await context.DishRatings
            .Join(context.Orders, rating => rating.OrderId, order => order.Id, (rating, order) => new { rating.MenuItemId, rating.Liked, order.Status })
            .Join(context.MenuItems, row => row.MenuItemId, dish => dish.Id, (row, dish) => new { dish.Name, row.Liked, row.Status })
            .ToListAsync();
        var shares = rows.GroupBy(row => row.Name).ToDictionary(group => group.Key, group => group.Average(row => row.Liked ? 1.0 : 0.0));
        rows.Should().HaveCount(summary.Ratings).And.OnlyContain(row => row.Status == OrderStatus.PickedUp);
        summary.ThumbsUp.Should().Be(rows.Count(row => row.Liked));
        shares.Keys.Should().BeEquivalentTo(Seeder.LikedShares.Keys);
        shares.Should().AllSatisfy(share => share.Value.Should().BeApproximately(Seeder.LikedShares[share.Key], 0.1));
    }

    [Fact]
    [Trait("Decision", "D66")]
    public async Task Given_ASeededWeek_When_ReadingTheOrderLines_Then_EachKeepsItsDishsPrice()
    {
        var database = NewDatabase();

        await SeedAsync(database, SyntheticRatings.StreamFor(42));

        await using var context = Context(database);
        var lines = await context.Set<OrderLine>()
            .Join(context.MenuItems, line => line.MenuItemId, dish => dish.Id, (line, dish) => new { line.UnitPrice, dish.Price })
            .ToListAsync();
        lines.Should().NotBeEmpty().And.OnlyContain(line => line.UnitPrice == line.Price.Amount && line.UnitPrice > 0);
    }

    [Fact]
    public async Task Given_TheSameSeed_When_SeedingWithAnotherRatingsStream_Then_TheOrdersAreTheSame()
    {
        var first = NewDatabase();
        var second = NewDatabase();

        var withSeedRatings = await SeedAsync(first, SyntheticRatings.StreamFor(42));
        var withOtherRatings = await SeedAsync(second, SyntheticRatings.StreamFor(7));

        withOtherRatings.Orders.Should().Be(withSeedRatings.Orders);
        withOtherRatings.Cancelled.Should().Be(withSeedRatings.Cancelled);
        withOtherRatings.CountedPortions.Should().Be(withSeedRatings.CountedPortions);
        withOtherRatings.Ratings.Should().NotBe(withSeedRatings.Ratings);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        _databases.ForEach(File.Delete);
    }

    private string NewDatabase()
    {
        var path = Path.Combine(Path.GetTempPath(), $"campuscanteen-seed-{Guid.NewGuid():N}.db");
        _databases.Add(path);
        return path;
    }

    private static async Task<SeedSummary> SeedAsync(string database, Random ratingsStream)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Canteen"] = $"Data Source={database}" })
            .Build();
        await using var services = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();
        services.MigrateDatabase();
        var calendar = new SeedCalendar(TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest"), new TimeOnly(10, 0), new HashSet<DateOnly>());
        var seeder = new Seeder(services, calendar, new Random(42), null, new SyntheticRatings(ratingsStream));

        return await seeder.RunAsync(calendar.WorkingDaysBefore(Today, 1), CancellationToken.None);
    }

    private static CampusCanteenDbContext Context(string database)
    {
        var options = new DbContextOptionsBuilder<CampusCanteenDbContext>();
        options.UseCanteenSqlite($"Data Source={database}");
        return new CampusCanteenDbContext(options.Options);
    }
}
