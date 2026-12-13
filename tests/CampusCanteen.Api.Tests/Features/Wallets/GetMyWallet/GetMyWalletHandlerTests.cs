using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Wallets.GetMyWallet;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Wallets.GetMyWallet;

[Trait("Decision", "D66")]
public sealed class GetMyWalletHandlerTests
{
    private readonly Guid _studentId = Guid.CreateVersion7();

    [Fact]
    public async Task Given_ASecondPage_When_Reading_Then_SkipsTheFirstAndGivesTheBalanceAndEntries()
    {
        var orderId = Guid.CreateVersion7();
        var charge = new WalletHistoryRow(
            Guid.CreateVersion7(), WalletEntryKind.Charge, -12.50m, new DateTime(2026, 11, 2, 7, 0, 0, DateTimeKind.Utc), orderId, new DateOnly(2026, 11, 2), ByCard: false);
        var card = new WalletHistoryRow(Guid.CreateVersion7(), WalletEntryKind.TopUp, 50m, charge.CreatedAtUtc, null, null, ByCard: true);
        var reader = new FakeWalletHistoryReader(new WalletHistoryPage(37.50m, [charge, card], 4));
        var handler = CreateHandler(reader, pageSize: 2);

        var result = await handler.HandleAsync(new GetMyWalletQuery(_studentId, 2), CancellationToken.None);

        reader.LastRequest.Should().Be((_studentId, 2, 2));
        result.Value.Should().BeEquivalentTo(new { Balance = 37.50m, Page = 2, PageSize = 2, TotalCount = 4 });
        result.Value.Entries.Should().Equal(
            new GetMyWalletEntryResponse(charge.Id, "Charge", -12.50m, charge.CreatedAtUtc, orderId, new DateOnly(2026, 11, 2), ByCard: false),
            new GetMyWalletEntryResponse(card.Id, "TopUp", 50m, card.CreatedAtUtc, null, null, ByCard: true));
    }

    [Fact]
    public async Task Given_NoWallet_When_Reading_Then_ReturnsZeroAndNoEntries()
    {
        var handler = CreateHandler(new FakeWalletHistoryReader(), pageSize: 20);

        var result = await handler.HandleAsync(new GetMyWalletQuery(_studentId, 1), CancellationToken.None);

        result.Value.Balance.Should().Be(0m);
        result.Value.Entries.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Given_APageBelowOne_When_Reading_Then_ReturnsInvalidPageAndReadsNothing(int page)
    {
        var reader = new FakeWalletHistoryReader();
        var handler = CreateHandler(reader, pageSize: 20);

        var result = await handler.HandleAsync(new GetMyWalletQuery(_studentId, page), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.InvalidPage");
        reader.LastRequest.Should().BeNull();
    }

    private static GetMyWalletHandler CreateHandler(FakeWalletHistoryReader reader, int pageSize) =>
        new(reader, Options.Create(new CanteenOptions { WalletEntriesPageSize = pageSize }));
}
