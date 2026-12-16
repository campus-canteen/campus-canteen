using CampusCanteen.Api.Features.Orders.MarkNoShow;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.MarkNoShow;

[Trait("Rule", "R39")]
public sealed class MarkNoShowNotificationTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    /// <summary>From Monday 09:30 to 12:16, one minute after the 12:00–12:15 window ended.</summary>
    private static readonly TimeSpan PastTheWindow = new(2, 46, 0);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Guid _soup = MenuItemBuilder.Active("Soup").Id;
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();

    [Fact]
    public async Task Given_AnOrderAtTheCounter_When_MarkedNoShow_Then_TellsTheStudentWithNoChargeInTheSameSave()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(Monday, _soup), _soup, _clock);
        _clock.Advance(PastTheWindow);

        await CreateHandler(order).HandleAsync(new MarkNoShowCommand(order.Id), CancellationToken.None);

        _notifications.Notifications.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            AccountId = order.StudentId,
            Kind = NotificationKind.NoShowRecorded,
            OrderId = (Guid?)order.Id,
            MenuDate = (DateOnly?)Monday,
            Amount = (decimal?)null,
            CreatedAtUtc = _clock.GetUtcNow().UtcDateTime,
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Decision", "D66")]
    public async Task Given_AWalletOrder_When_MarkedNoShow_Then_TheNotificationHoldsTheChargeKept()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup);
        var wallet = WalletBuilder.Holding(Guid.CreateVersion7(), 100m, _clock);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, new NewOrderLine(_soup, 2) { UnitPrice = 11.5m });
        _clock.Advance(PastTheWindow);

        await CreateHandler(order).HandleAsync(new MarkNoShowCommand(order.Id), CancellationToken.None);

        _notifications.Notifications.Should().ContainSingle().Which.Amount.Should().Be(23m);
    }

    [Fact]
    public async Task Given_TooEarly_When_MarkingNoShow_Then_TellsNobody()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(Monday, _soup), _soup, _clock);

        await CreateHandler(order).HandleAsync(new MarkNoShowCommand(order.Id), CancellationToken.None);

        _notifications.Notifications.Should().BeEmpty();
    }

    private MarkNoShowHandler CreateHandler(Order order) =>
        new(new FakeOrderRepository(order), _notifications, _unitOfWork, _clock.ToCanteenClock());
}
