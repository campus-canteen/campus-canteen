using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Orders.GetMyOrders;
using CampusCanteen.Domain.Orders;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Orders.GetMyOrders;

public sealed class GetMyOrdersHandlerTests
{
    private static readonly Guid Student = Guid.Parse("01a10000-0000-7000-8000-0000000000aa");
    private static readonly DateOnly Monday = new(2026, 11, 2);

    [Fact]
    public async Task Given_ThirdPage_When_Listing_Then_AsksTheReaderForThatPageAndTheFilter()
    {
        var reader = new FakeStudentOrdersReader();
        var handler = CreateHandler(reader, pageSize: 5);

        await handler.HandleAsync(new GetMyOrdersQuery(Student, Monday, Monday.AddDays(4), 3), CancellationToken.None);

        reader.LastCall.Should().Be((Student, (DateOnly?)Monday, (DateOnly?)Monday.AddDays(4), 10, 5));
    }

    [Fact]
    public async Task Given_OrdersInThePage_When_Listing_Then_MapsThemWithStatusAsTextAndThePageInfo()
    {
        var row = new StudentOrderRow(
            Guid.CreateVersion7(),
            Monday,
            new TimeOnly(12, 0),
            new TimeOnly(12, 15),
            OrderStatus.Cancelled,
            new DateTime(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc),
            [new StudentOrderLineRow(Guid.CreateVersion7(), "Tomato soup", 2, true, 6.5m), new StudentOrderLineRow(Guid.CreateVersion7(), "Pasta", 1, null, 12m)],
            OrderPayment.Wallet);
        var handler = CreateHandler(new FakeStudentOrdersReader(new StudentOrdersPage([row], 21)), pageSize: 20);

        var result = await handler.HandleAsync(new GetMyOrdersQuery(Student, null, null, 1), CancellationToken.None);

        result.Value.Page.Should().Be(1);
        result.Value.PageSize.Should().Be(20);
        result.Value.TotalCount.Should().Be(21);
        var item = result.Value.Items.Should().ContainSingle().Subject;
        item.Should().BeEquivalentTo(new
        {
            row.Id,
            MenuDate = Monday,
            PickupStart = new TimeOnly(12, 0),
            PickupEnd = new TimeOnly(12, 15),
            Status = "Cancelled",
            row.PlacedAtUtc,
            CanRate = false,
            Payment = "Wallet",
            Total = 25m,
        });
        item.Lines.Should().Equal(
            new GetMyOrdersLineResponse(row.Lines[0].MenuItemId, "Tomato soup", 2, true, 6.5m),
            new GetMyOrdersLineResponse(row.Lines[1].MenuItemId, "Pasta", 1, null, 12m));
    }

    [Theory]
    [Trait("Rule", "R31")]
    [InlineData(OrderStatus.PickedUp, 0, true)]
    [InlineData(OrderStatus.PickedUp, -7, true)]
    [InlineData(OrderStatus.PickedUp, -8, false)]
    [InlineData(OrderStatus.NoShow, 0, false)]
    [InlineData(OrderStatus.Placed, 0, false)]
    [InlineData(OrderStatus.Cancelled, 0, false)]
    public async Task Given_AnOrder_When_Listing_Then_CanRateOnlyWhenPickedUpWithinSevenDays(
        OrderStatus status,
        int menuDateOffset,
        bool expected)
    {
        var row = new StudentOrderRow(
            Guid.CreateVersion7(),
            Monday.AddDays(menuDateOffset),
            new TimeOnly(12, 0),
            new TimeOnly(12, 15),
            status,
            new DateTime(2026, 10, 20, 7, 30, 0, DateTimeKind.Utc),
            [new StudentOrderLineRow(Guid.CreateVersion7(), "Tomato soup", 1, null, 10m)],
            OrderPayment.AtCounter);
        var handler = CreateHandler(new FakeStudentOrdersReader(new StudentOrdersPage([row], 1)), pageSize: 20);

        var result = await handler.HandleAsync(new GetMyOrdersQuery(Student, null, null, 1), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.CanRate.Should().Be(expected);
    }

    [Fact]
    public async Task Given_NoOrders_When_Listing_Then_ReturnsAnEmptyPage()
    {
        var handler = CreateHandler(new FakeStudentOrdersReader(), pageSize: 20);

        var result = await handler.HandleAsync(new GetMyOrdersQuery(Student, null, null, 1), CancellationToken.None);

        result.Value.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Theory]
    [MemberData(nameof(InvalidQueries))]
    public async Task Given_InvalidQuery_When_Listing_Then_ReturnsItsValidationErrorAndDoesNotRead(
        Guid studentId,
        int fromOffset,
        int toOffset,
        int page,
        string expectedCode)
    {
        var reader = new FakeStudentOrdersReader();
        var handler = CreateHandler(reader, pageSize: 20);
        var query = new GetMyOrdersQuery(studentId, Monday.AddDays(fromOffset), Monday.AddDays(toOffset), page);

        var result = await handler.HandleAsync(query, CancellationToken.None);

        result.Error.Code.Should().Be(expectedCode);
        reader.LastCall.Should().BeNull();
    }

    public static TheoryData<Guid, int, int, int, string> InvalidQueries() => new()
    {
        { Guid.Empty, 0, 0, 1, "Order.StudentRequired" },
        { Student, 1, 0, 1, "Order.InvalidDateRange" },
        { Student, 0, 0, 0, "Order.InvalidPage" },
        { Student, 0, 0, -1, "Order.InvalidPage" },
    };

    private static GetMyOrdersHandler CreateHandler(FakeStudentOrdersReader reader, int pageSize) =>
        new(reader, Options.Create(new CanteenOptions { OrdersPageSize = pageSize }), TestClock.MondayMorning().ToCanteenClock());
}
