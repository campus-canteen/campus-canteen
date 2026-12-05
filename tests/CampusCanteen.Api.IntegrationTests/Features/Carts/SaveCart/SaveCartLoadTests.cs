using CampusCanteen.Domain.Carts;

namespace CampusCanteen.Api.IntegrationTests.Features.Carts.SaveCart;

/// <summary>
/// D60's "the last save wins" under a race: two tabs of one student save the day's first cart at once. Both inserts aim
/// at the same (student, date) row; whatever the interleaving, both answer 204 (the loser of the unique index is retried
/// once and replaces the winner's cart) and one cart is left, holding one of the two saves.
/// </summary>
public sealed class SaveCartLoadTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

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
            foreach (var run in Enumerable.Range(1, 5))
            {
                runs.Add(database, run);
            }
        }

        return runs;
    }

    [Theory]
    [MemberData(nameof(Runs))]
    [Trait("Rule", "R28")]
    public async Task Given_TwoTabs_When_BothSaveTheFirstCartAtOnce_Then_BothAnswer204AndOneCartIsLeft(string database, int run)
    {
        using var factory = Databases[database]();
        var manager = await factory.CreateClientAsAsync(AccountRole.Manager);
        var dish = await manager.CreateMenuItemAsync($"Soup {run}");
        await manager.PublishMenuAsync(Monday, dish.Id);
        var student = await factory.CreateStudentAsync();

        var responses = await Task.WhenAll(
            student.SaveCartAsync(Monday, null, (dish.Id, 1)),
            student.SaveCartAsync(Monday, null, (dish.Id, 2)));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent);
        var cart = await factory.InDatabaseAsync(db => db.Carts.AsNoTracking().SingleAsync());
        cart.Lines.Should().ContainSingle().Which.Should().BeOneOf(new CartLine(dish.Id, 1), new CartLine(dish.Id, 2));
    }
}
