using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Domain.Tests.Orders;

[Trait("Decision", "D66")]
public class OrderPaymentTests
{
    private static readonly Guid Student = Guid.Parse("01a10000-0000-7000-8000-0000000000aa");
    private static readonly Guid Soup = Guid.Parse("01a10000-0000-7000-8000-000000000001");
    private static readonly Guid Pasta = Guid.Parse("01a10000-0000-7000-8000-000000000002");
    private static readonly DateOnly MenuDate = new(2026, 11, 2);
    private static readonly PickupWindow Noon = PickupWindow.Create(new TimeOnly(12, 0), new TimeOnly(12, 15)).Value;
    private static readonly DateTime PlacedAt = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime Cutoff = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Given_PricedLines_When_Placing_Then_EachLineKeepsItsPriceAndTheTotalIsTheirSum()
    {
        var order = Place(OrderPayment.Wallet, Line(Soup, 2, 7.5m), Line(Pasta, 1, 12m));

        order.Payment.Should().Be(OrderPayment.Wallet);
        order.Lines.Select(line => line.UnitPrice).Should().Equal(7.5m, 12m);
        order.Lines[0].Total.Should().Be(15m);
        order.Total.Should().Be(27m);
    }

    [Fact]
    public void Given_NoMethod_When_Placing_Then_IsPaidAtTheCounter()
    {
        var order = Order.Place(Student, MenuDate, Noon, PlacedAt, [Line(Soup, 1, 5m)]).Value;

        order.Payment.Should().Be(OrderPayment.AtCounter);
        order.Total.Should().Be(5m);
    }

    [Theory]
    [InlineData(null, OrderPayment.AtCounter)]
    [InlineData("", OrderPayment.AtCounter)]
    [InlineData("  ", OrderPayment.AtCounter)]
    [InlineData("Wallet", OrderPayment.Wallet)]
    [InlineData(" wallet ", OrderPayment.Wallet)]
    [InlineData("ATCOUNTER", OrderPayment.AtCounter)]
    public void Given_AMethodOrNone_When_Parsing_Then_ReturnsIt(string? value, OrderPayment expected)
    {
        var payment = Order.ParsePayment(value);

        payment.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData("Card")]
    [InlineData("1")]
    [InlineData("0")]
    public void Given_AnUnknownMethod_When_Parsing_Then_ReturnsPaymentInvalid(string value)
    {
        var payment = Order.ParsePayment(value);

        payment.Error.Code.Should().Be("Order.PaymentInvalid");
    }

    [Fact]
    public void Given_NewAndKeptDishes_When_PricingAChange_Then_AKeptDishKeepsItsPriceAndANewOneTakesItsOwn()
    {
        var order = Place(OrderPayment.Wallet, Line(Soup, 1, 7.5m));

        var total = order.TotalAfter([Line(Soup, 2, 99m), Line(Pasta, 1, 12m)]);

        total.Should().Be(27m);
    }

    [Fact]
    public void Given_NewAndKeptDishes_When_Changing_Then_TheTotalIsTheOnePricedBefore()
    {
        var order = Place(OrderPayment.Wallet, Line(Soup, 1, 7.5m), Line(Pasta, 1, 12m));
        NewOrderLine[] lines = [Line(Soup, 3, 99m), Line(Guid.CreateVersion7(), 1, 4m)];
        var priced = order.TotalAfter(lines);

        order.Change(lines, Noon, PlacedAt, Cutoff);

        order.Total.Should().Be(priced).And.Be(26.5m);
        order.Lines.Single(line => line.MenuItemId == Soup).UnitPrice.Should().Be(7.5m);
        order.Payment.Should().Be(OrderPayment.Wallet);
    }

    private static Order Place(OrderPayment payment, params NewOrderLine[] lines) =>
        Order.Place(new NewOrder(Student, MenuDate, Noon, PlacedAt, lines, payment)).Value;

    private static NewOrderLine Line(Guid dish, int quantity, decimal price) => new(dish, quantity) { UnitPrice = price };
}
