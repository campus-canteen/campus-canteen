using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.RateOrderDishes;

/// <summary>
/// R31's "one rating per order and dish" under a race: a double tap sends the first rating of one dish twice at once,
/// up then down. Both inserts aim at the same (order, dish) row; whatever the interleaving, both answer 204 (the loser of
/// the unique index is retried once and changes the winner's rating) and one rating is left, holding one of the two.
/// </summary>
public sealed class RateOrderDishesLoadTests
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
    [Trait("Rule", "R31")]
    public async Task Given_ADoubleTap_When_BothFirstRatingsOfADishArriveAtOnce_Then_BothAnswer204AndOneRatingIsLeft(string database, int run)
    {
        using var factory = Databases[database]();
        var manager = await factory.CreateClientAsAsync(AccountRole.Manager);
        var dish = await manager.CreateMenuItemAsync($"Soup {run}");
        await manager.PublishMenuAsync(Monday, dish.Id);
        var student = await factory.CreateStudentAsync();
        var orderId = (await student.PlaceOrderAsync(Monday, dish.Id)).Id;
        await (await factory.CreateClientAsAsync(AccountRole.CounterStaff)).MarkPickedUpAsync(orderId);

        var responses = await Task.WhenAll(
            student.RateAsync(orderId, (dish.Id, true)),
            student.RateAsync(orderId, (dish.Id, false)));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent);
        var rating = await factory.InDatabaseAsync(db => db.DishRatings.AsNoTracking().SingleAsync());
        rating.MenuItemId.Should().Be(dish.Id);
        (await factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync())).Status.Should().Be(OrderStatus.PickedUp);
    }
}
