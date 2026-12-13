using CampusCanteen.Domain.Wallets;

using Xunit.Abstractions;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.PlaceOrder;

/// <summary>
/// The wallet's hard rule under load (D66): one student places <see cref="Orders"/> wallet orders at once, one per day
/// (R11 allows one a day), with money for only <see cref="Affordable"/> of them. Whatever the interleaving, the balance
/// never goes below zero, every 201 has its charge and every refusal is a 422 or a 409. Five runs on each setup
/// <see cref="PlaceOrderLoadTests"/> uses.
/// </summary>
[Trait("Decision", "D66")]
public sealed class WalletLoadTests(ITestOutputHelper output)
{
    private const int Orders = 10;
    private const int Affordable = 3;
    private const decimal Price = 10m;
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
    [Trait("Rule", "R5")]
    public async Task Given_MoneyForFewerOrdersThanPlaced_When_AllArePlacedAtOnce_Then_TheBalanceNeverGoesBelowZero(string database, int run)
    {
        using var factory = Databases[database]();
        var manager = await factory.CreateClientAsAsync(AccountRole.Manager);
        var dish = await manager.CreateMenuItemAsync("Tomato soup", Price);
        var days = Enumerable.Range(0, Orders).Select(day => Monday.AddDays(day)).ToList();
        foreach (var day in days)
        {
            await manager.PublishMenuAsync(day, dish.Id);
        }

        var student = await factory.CreateStudentAsync();
        var studentId = await student.AccountIdAsync();
        await factory.FundWalletAsync(studentId, Affordable * Price);

        var responses = await Task.WhenAll(days.Select(day => student.PostAsJsonAsync(
            ApiClientExtensions.Orders,
            ApiClientExtensions.OrderRequest(day, dish.Id) with { Payment = "Wallet" })));

        var created = responses.Count(response => response.StatusCode == HttpStatusCode.Created);
        var refusals = await Task.WhenAll(responses.Where(response => response.StatusCode != HttpStatusCode.Created).Select(response => response.ReadProblemCodeAsync()));
        output.WriteLine($"{database}, run {run}: {created} × 201, refusals {string.Join(", ", refusals.GroupBy(code => code).Select(group => $"{group.Count()} × {group.Key}"))}");
        refusals.Should().OnlyContain(code => code == "Wallet.InsufficientFunds" || code == "Concurrency.Conflict");
        created.Should().BeInRange(1, Affordable);
        (await factory.BalanceAsync(studentId)).Should().Be((Affordable - created) * Price).And.BeGreaterThanOrEqualTo(0m);
        (await factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(created);
        (await factory.InDatabaseAsync(db => db.Set<WalletEntry>().CountAsync(entry => entry.Kind == WalletEntryKind.Charge))).Should().Be(created);
    }
}
