using CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;

using Microsoft.AspNetCore.Hosting;

namespace CampusCanteen.Api.IntegrationTests.Features.Wallets.ConfirmCardTopUp;

/// <summary>
/// One paid checkout delivered <see cref="Deliveries"/> times at once (D67: Stripe may send an event more than once).
/// Whatever the interleaving, the wallet is credited once; every other delivery is <c>AlreadyCredited</c>, or a 409 that
/// Stripe sends again. Five runs on each setup <c>WalletLoadTests</c> uses.
/// </summary>
[Trait("Decision", "D67")]
public sealed class CardTopUpLoadTests
{
    private const int Deliveries = 8;

    public static TheoryData<bool, int> Runs()
    {
        var runs = new TheoryData<bool, int>();
        foreach (var run in Enumerable.Range(1, 5))
        {
            runs.Add(true, run);
            runs.Add(false, run);
        }

        return runs;
    }

    [Theory]
    [MemberData(nameof(Runs))]
    [Trait("Rule", "R5")]
    public async Task Given_OneCheckout_When_ItsEventArrivesManyTimesAtOnce_Then_ItIsCreditedOnce(bool onFile, int run)
    {
        using var factory = onFile ? ParallelCanteenApiFactory.OnTemporaryFile() : ParallelCanteenApiFactory.OnSharedCacheMemory();
        var student = await factory.AddAccountAsync($"ana.{run}@info.uaic.ro", AccountRole.Student);
        await using var taking = factory.WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in StripeEvents.Settings())
            {
                builder.UseSetting(key, value);
            }
        });
        using var stripe = taking.CreateClient();
        var payload = StripeEvents.Completed(student.Id);
        var signature = StripeEvents.Sign(payload, factory.Clock.GetUtcNow());

        var responses = await Task.WhenAll(Enumerable.Range(0, Deliveries).Select(_ => stripe.PostStripeEventAsync(payload, signature)));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.Conflict);
        var outcomes = await Task.WhenAll(responses
            .Where(response => response.StatusCode == HttpStatusCode.OK)
            .Select(async response => (await response.Content.ReadFromJsonAsync<ConfirmCardTopUpResponse>())!.Outcome));
        outcomes.Count(outcome => outcome == "Credited").Should().Be(1);
        outcomes.Should().OnlyContain(outcome => outcome == "Credited" || outcome == "AlreadyCredited");
        (await factory.BalanceAsync(student.Id)).Should().Be(50m);
    }
}
