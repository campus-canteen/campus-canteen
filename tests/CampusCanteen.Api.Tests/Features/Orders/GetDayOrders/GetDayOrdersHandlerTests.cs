using CampusCanteen.Api.Features.Orders.GetDayOrders;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.GetDayOrders;

public sealed class GetDayOrdersHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    [Fact]
    public async Task Given_ADate_When_Listing_Then_AsksTheReaderForThatDate()
    {
        var reader = new FakeDayOrdersReader();
        var handler = new GetDayOrdersHandler(reader);

        await handler.HandleAsync(new GetDayOrdersQuery(Monday), CancellationToken.None);

        reader.LastDate.Should().Be(Monday);
    }

    [Fact]
    public async Task Given_OrdersThatDay_When_Listing_Then_MapsThemInTheReadersOrderWithStatusAsText()
    {
        var first = new DayOrderRow(
            Guid.CreateVersion7(),
            "Ana Pop (SYNTHETIC)",
            new TimeOnly(12, 0),
            new TimeOnly(12, 15),
            OrderStatus.PickedUp,
            [new DayOrderLine(Guid.CreateVersion7(), "Tomato soup", 2, 6.5m), new DayOrderLine(Guid.CreateVersion7(), "Pasta", 1, 12m)],
            OrderPayment.Wallet);
        var second = first with
        {
            Id = Guid.CreateVersion7(),
            StudentName = null,
            Status = OrderStatus.NoShow,
            Lines = [],
            Payment = OrderPayment.AtCounter,
        };
        var handler = new GetDayOrdersHandler(new FakeDayOrdersReader([first, second]));

        var result = await handler.HandleAsync(new GetDayOrdersQuery(Monday), CancellationToken.None);

        result.Value.Date.Should().Be(Monday);
        result.Value.Items.Select(item => (item.Id, item.StudentName, item.Status)).Should().Equal(
            (first.Id, "Ana Pop (SYNTHETIC)", "PickedUp"),
            (second.Id, (string?)null, "NoShow"));
        result.Value.Items[0].PickupStart.Should().Be(new TimeOnly(12, 0));
        result.Value.Items[0].PickupEnd.Should().Be(new TimeOnly(12, 15));
        result.Value.Items[0].Lines.Should().Equal(
            new GetDayOrdersLineResponse(first.Lines[0].MenuItemId, "Tomato soup", 2, 6.5m),
            new GetDayOrdersLineResponse(first.Lines[1].MenuItemId, "Pasta", 1, 12m));
        result.Value.Items.Select(item => (item.Payment, item.Total)).Should().Equal(("Wallet", 25m), ("AtCounter", 0m));
        result.Value.Items[1].Lines.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NoOrdersThatDay_When_Listing_Then_ReturnsAnEmptyList()
    {
        var handler = new GetDayOrdersHandler(new FakeDayOrdersReader());

        var result = await handler.HandleAsync(new GetDayOrdersQuery(Monday), CancellationToken.None);

        result.Value.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NoDate_When_Listing_Then_ReturnsMenuDateRequiredAndDoesNotRead()
    {
        var reader = new FakeDayOrdersReader();
        var handler = new GetDayOrdersHandler(reader);

        var result = await handler.HandleAsync(new GetDayOrdersRequest(null).ToQuery(), CancellationToken.None);

        result.Error.Code.Should().Be("Order.MenuDateRequired");
        reader.LastDate.Should().BeNull();
    }
}
