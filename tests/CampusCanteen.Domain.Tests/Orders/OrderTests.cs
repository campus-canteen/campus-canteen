using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Domain.Tests.Orders;

public class OrderTests
{
    private static readonly Guid Student = Guid.Parse("01a10000-0000-7000-8000-0000000000aa");
    private static readonly Guid Soup = Guid.Parse("01a10000-0000-7000-8000-000000000001");
    private static readonly Guid Pasta = Guid.Parse("01a10000-0000-7000-8000-000000000002");
    private static readonly DateOnly MenuDate = new(2026, 11, 2);
    private static readonly PickupWindow Noon = PickupWindow.Create(new TimeOnly(12, 0), new TimeOnly(12, 15)).Value;

    // Monday 2 Nov 2026 in Bucharest (EET, UTC+2): 09:30 local, the 10:00 cutoff, the end of the 12:00-12:15 window.
    private static readonly DateTime PlacedAt = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime Cutoff = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime PickupEnd = new(2026, 11, 2, 10, 15, 0, DateTimeKind.Utc);

    [Fact]
    public void Given_ValidInput_When_Placing_Then_ReturnsAPlacedOrderWithItsLines()
    {
        NewOrderLine[] lines = [new(Soup, 1), new(Pasta, 2)];

        var order = Order.Place(Student, MenuDate, Noon, PlacedAt, lines);

        order.Value.Status.Should().Be(OrderStatus.Placed);
        order.Value.Id.Version.Should().Be(7);
        order.Value.StudentId.Should().Be(Student);
        order.Value.MenuDate.Should().Be(MenuDate);
        order.Value.Pickup.Should().Be(Noon);
        order.Value.PlacedAtUtc.Should().Be(PlacedAt);
        order.Value.Lines.Should().HaveCount(2);
        order.Value.Lines[1].Quantity.Should().Be(2);
        order.Value.Lines[1].Id.Version.Should().Be(7);
    }

    [Fact]
    public void Given_NoStudent_When_Placing_Then_ReturnsStudentRequired()
    {
        var student = Guid.Empty;

        var order = Order.Place(student, MenuDate, Noon, PlacedAt, [new(Soup, 1)]);

        order.Error.Code.Should().Be("Order.StudentRequired");
    }

    [Fact]
    public void Given_NoMenuDate_When_Placing_Then_ReturnsMenuDateRequired()
    {
        var date = default(DateOnly);

        var order = Order.Place(Student, date, Noon, PlacedAt, [new(Soup, 1)]);

        order.Error.Code.Should().Be("Order.MenuDateRequired");
    }

    [Fact]
    public void Given_NoPlacementTime_When_Placing_Then_ReturnsPlacedAtRequired()
    {
        var placedAt = default(DateTime);

        var order = Order.Place(Student, MenuDate, Noon, placedAt, [new(Soup, 1)]);

        order.Error.Code.Should().Be("Order.PlacedAtRequired");
    }

    [Fact]
    public void Given_LocalPlacementTime_When_Placing_Then_Throws()
    {
        var local = DateTime.SpecifyKind(PlacedAt, DateTimeKind.Local);

        var place = () => Order.Place(Student, MenuDate, Noon, local, [new(Soup, 1)]);

        place.Should().Throw<ArgumentException>().WithParameterName("placedAtUtc");
    }

    [Fact]
    public void Given_NoLines_When_Placing_Then_ReturnsEmptyLines()
    {
        NewOrderLine[] lines = [];

        var order = Order.Place(Student, MenuDate, Noon, PlacedAt, lines);

        order.Error.Code.Should().Be("Order.EmptyLines");
    }

    [Fact]
    public void Given_SameDishTwice_When_Placing_Then_ReturnsDuplicateLine()
    {
        NewOrderLine[] lines = [new(Soup, 1), new(Soup, 2)];

        var order = Order.Place(Student, MenuDate, Noon, PlacedAt, lines);

        order.Error.Code.Should().Be("Order.DuplicateLine");
    }

    [Fact]
    public void Given_LineWithoutDish_When_Placing_Then_ReturnsMenuItemRequired()
    {
        NewOrderLine[] lines = [new(Guid.Empty, 1)];

        var order = Order.Place(Student, MenuDate, Noon, PlacedAt, lines);

        order.Error.Code.Should().Be("Order.MenuItemRequired");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_QuantityBelowOne_When_Placing_Then_ReturnsInvalidQuantity(int quantity)
    {
        NewOrderLine[] lines = [new(Soup, quantity)];

        var order = Order.Place(Student, MenuDate, Noon, PlacedAt, lines);

        order.Error.Code.Should().Be("Order.InvalidQuantity");
    }

    [Fact]
    public void Given_NoPickupWindow_When_Placing_Then_Throws()
    {
        var place = () => Order.Place(Student, MenuDate, null!, PlacedAt, [new(Soup, 1)]);

        place.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_NullLines_When_Placing_Then_Throws()
    {
        var place = () => Order.Place(Student, MenuDate, Noon, PlacedAt, null!);

        place.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_ValidRequest_When_CheckingCanPlace_Then_Succeeds()
    {
        NewOrderLine[] lines = [new(Soup, 1), new(Pasta, 2)];

        var result = Order.CanPlace(Student, MenuDate, lines);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public void Given_InvalidRequest_When_CheckingCanPlace_Then_ReturnsItsValidationError(
        Guid student,
        DateOnly menuDate,
        NewOrderLine[] lines,
        string expectedCode)
    {
        var result = Order.CanPlace(student, menuDate, lines);

        result.Error.Code.Should().Be(expectedCode);
    }

    [Fact]
    public void Given_NullLines_When_CheckingCanPlace_Then_Throws()
    {
        var check = () => Order.CanPlace(Student, MenuDate, null!);

        check.Should().Throw<ArgumentNullException>();
    }

    public static TheoryData<Guid, DateOnly, NewOrderLine[], string> InvalidRequests() => new()
    {
        { Guid.Empty, MenuDate, [new(Soup, 1)], "Order.StudentRequired" },
        { Student, default, [new(Soup, 1)], "Order.MenuDateRequired" },
        { Student, MenuDate, [], "Order.EmptyLines" },
        { Student, MenuDate, [new(Soup, 1), new(Soup, 2)], "Order.DuplicateLine" },
        { Student, MenuDate, [new(Guid.Empty, 1)], "Order.MenuItemRequired" },
        { Student, MenuDate, [new(Soup, 0)], "Order.InvalidQuantity" },
    };

    [Fact]
    public void Given_ValidLines_When_CheckingCanChange_Then_Succeeds()
    {
        NewOrderLine[] lines = [new(Soup, 2), new(Pasta, 1)];

        var result = Order.CanChange(lines);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(InvalidChanges))]
    public void Given_InvalidLines_When_CheckingCanChange_Then_ReturnsItsValidationError(NewOrderLine[] lines, string expectedCode)
    {
        var result = Order.CanChange(lines);

        result.Error.Code.Should().Be(expectedCode);
    }

    [Fact]
    public void Given_NullLines_When_CheckingCanChange_Then_Throws()
    {
        var check = () => Order.CanChange(null!);

        check.Should().Throw<ArgumentNullException>();
    }

    public static TheoryData<NewOrderLine[], string> InvalidChanges() => new()
    {
        { [], "Order.EmptyLines" },
        { [new(Soup, 1), new(Soup, 2)], "Order.DuplicateLine" },
        { [new(Guid.Empty, 1)], "Order.MenuItemRequired" },
        { [new(Soup, 0)], "Order.InvalidQuantity" },
    };

    [Fact]
    [Trait("Rule", "R20")]
    public void Given_PlacedOrderBeforeTheCutoff_When_CheckingCanBeChanged_Then_Succeeds()
    {
        var order = PlacedOrder();

        var result = order.CanBeChanged(PlacedAt, Cutoff);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [Trait("Rule", "R20")]
    [InlineData(0)]
    [InlineData(1)]
    public void Given_CutoffReachedOrPassed_When_CheckingCanBeChanged_Then_ReturnsOrdersClosed(int secondsAfterCutoff)
    {
        var order = PlacedOrder();

        var result = order.CanBeChanged(Cutoff.AddSeconds(secondsAfterCutoff), Cutoff);

        result.Error.Code.Should().Be("Order.OrdersClosed");
    }

    [Fact]
    [Trait("Rule", "R20")]
    public void Given_CancelledOrder_When_CheckingCanBeChanged_Then_ReturnsInvalidTransition()
    {
        var order = PlacedOrder();
        order.Cancel(PlacedAt, Cutoff);

        var result = order.CanBeChanged(PlacedAt, Cutoff);

        result.Error.Code.Should().Be("Order.InvalidTransition");
    }

    [Fact]
    public void Given_LocalTime_When_CheckingCanBeChanged_Then_Throws()
    {
        var order = PlacedOrder();

        var check = () => order.CanBeChanged(DateTime.SpecifyKind(PlacedAt, DateTimeKind.Local), Cutoff);

        check.Should().Throw<ArgumentException>();
    }

    [Fact]
    [Trait("Rule", "R20")]
    public void Given_PlacedOrder_When_Changing_Then_KeepsTheLineOfAKeptDishAndReplacesTheRest()
    {
        var order = Order.Place(Student, MenuDate, Noon, PlacedAt, [new(Soup, 1), new(Pasta, 1)]).Value;
        var soupLine = order.Lines[0].Id;
        var salad = Guid.Parse("01a10000-0000-7000-8000-000000000003");

        var result = order.Change([new(Soup, 3), new(salad, 2)], Noon, PlacedAt, Cutoff);

        result.IsSuccess.Should().BeTrue();
        order.Lines.Should().HaveCount(2);
        order.Lines.Should().ContainSingle(line => line.Id == soupLine && line.MenuItemId == Soup && line.Quantity == 3);
        order.Lines.Should().ContainSingle(line => line.MenuItemId == salad && line.Quantity == 2);
        order.Lines.Should().NotContain(line => line.MenuItemId == Pasta);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public void Given_PlacedOrder_When_ChangingTheWindow_Then_HasTheNewWindowAndTheSameDate()
    {
        var order = PlacedOrder();
        var later = PickupWindow.Create(new TimeOnly(12, 15), new TimeOnly(12, 30)).Value;

        var result = order.Change([new(Soup, 1)], later, PlacedAt, Cutoff);

        result.IsSuccess.Should().BeTrue();
        order.Pickup.Should().Be(later);
        order.MenuDate.Should().Be(MenuDate);
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public void Given_CutoffPassed_When_Changing_Then_ReturnsOrdersClosedAndLeavesTheOrderAsItWas()
    {
        var order = PlacedOrder();
        var later = PickupWindow.Create(new TimeOnly(12, 15), new TimeOnly(12, 30)).Value;

        var result = order.Change([new(Soup, 2)], later, Cutoff, Cutoff);

        result.Error.Code.Should().Be("Order.OrdersClosed");
        order.Lines.Should().ContainSingle(line => line.Quantity == 1);
        order.Pickup.Should().Be(Noon);
    }

    [Fact]
    public void Given_InvalidLine_When_Changing_Then_ReturnsItsErrorAndLeavesTheOrderAsItWas()
    {
        var order = PlacedOrder();

        var result = order.Change([new(Soup, 2), new(Pasta, 0)], Noon, PlacedAt, Cutoff);

        result.Error.Code.Should().Be("Order.InvalidQuantity");
        order.Lines.Should().ContainSingle(line => line.MenuItemId == Soup && line.Quantity == 1);
    }

    [Fact]
    public void Given_NoPickupWindow_When_Changing_Then_Throws()
    {
        var order = PlacedOrder();

        var change = () => order.Change([new(Soup, 1)], null!, PlacedAt, Cutoff);

        change.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    [Trait("Rule", "R2")]
    public void Given_PlacedOrderBeforeTheCutoff_When_Cancelling_Then_IsCancelled()
    {
        var order = PlacedOrder();

        var result = order.Cancel(Cutoff.AddSeconds(-1), Cutoff);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Theory]
    [Trait("Rule", "R2")]
    [InlineData(0)]
    [InlineData(60)]
    public void Given_CutoffReachedOrPassed_When_Cancelling_Then_ReturnsCancelWindowClosed(int secondsAfterCutoff)
    {
        var order = PlacedOrder();

        var result = order.Cancel(Cutoff.AddSeconds(secondsAfterCutoff), Cutoff);

        result.Error.Code.Should().Be("Order.CancelWindowClosed");
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public void Given_CancelledOrder_When_CancellingAgain_Then_ReturnsInvalidTransition()
    {
        var order = PlacedOrder();
        order.Cancel(PlacedAt, Cutoff);

        var result = order.Cancel(PlacedAt, Cutoff);

        result.Error.Code.Should().Be("Order.InvalidTransition");
    }

    [Fact]
    public void Given_LocalTime_When_Cancelling_Then_Throws()
    {
        var order = PlacedOrder();
        var local = DateTime.SpecifyKind(PlacedAt, DateTimeKind.Local);

        var cancel = () => order.Cancel(local, Cutoff);

        cancel.Should().Throw<ArgumentException>().WithParameterName("nowUtc");
    }

    [Fact]
    [Trait("Rule", "R7")]
    public void Given_PlacedOrderOnItsMenuDate_When_MarkingPickedUp_Then_IsPickedUp()
    {
        var order = PlacedOrder();

        var result = order.MarkPickedUp(MenuDate);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public void Given_AnotherDay_When_MarkingPickedUp_Then_ReturnsNotOnMenuDate()
    {
        var order = PlacedOrder();

        var result = order.MarkPickedUp(MenuDate.AddDays(1));

        result.Error.Code.Should().Be("Order.NotOnMenuDate");
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public void Given_PickedUpOrder_When_MarkingPickedUpAgain_Then_ReturnsInvalidTransition()
    {
        var order = PlacedOrder();
        order.MarkPickedUp(MenuDate);

        var result = order.MarkPickedUp(MenuDate);

        result.Error.Code.Should().Be("Order.InvalidTransition");
    }

    [Theory]
    [Trait("Rule", "R6")]
    [InlineData(0)]
    [InlineData(60)]
    public void Given_PickupWindowEnded_When_MarkingNoShow_Then_IsNoShow(int secondsAfterEnd)
    {
        var order = PlacedOrder();

        var result = order.MarkNoShow(PickupEnd.AddSeconds(secondsAfterEnd), PickupEnd);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.NoShow);
    }

    [Fact]
    [Trait("Rule", "R6")]
    public void Given_PickupWindowNotEnded_When_MarkingNoShow_Then_ReturnsTooEarlyForNoShow()
    {
        var order = PlacedOrder();

        var result = order.MarkNoShow(PickupEnd.AddSeconds(-1), PickupEnd);

        result.Error.Code.Should().Be("Order.TooEarlyForNoShow");
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R6")]
    public void Given_PickedUpOrder_When_MarkingNoShow_Then_ReturnsInvalidTransition()
    {
        var order = PlacedOrder();
        order.MarkPickedUp(MenuDate);

        var result = order.MarkNoShow(PickupEnd, PickupEnd);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        order.Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    public void Given_LocalEndOfWindow_When_MarkingNoShow_Then_Throws()
    {
        var order = PlacedOrder();
        var local = DateTime.SpecifyKind(PickupEnd, DateTimeKind.Local);

        var markNoShow = () => order.MarkNoShow(PickupEnd, local);

        markNoShow.Should().Throw<ArgumentException>().WithParameterName("pickupEndUtc");
    }

    [Fact]
    [Trait("Rule", "R27")]
    public void Given_PickedUpOrderOnItsMenuDate_When_UndoingMark_Then_IsPlaced()
    {
        var order = PlacedOrder();
        order.MarkPickedUp(MenuDate);

        var result = order.UndoMark(MenuDate);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public void Given_NoShowOrderOnItsMenuDate_When_UndoingMark_Then_IsPlaced()
    {
        var order = PlacedOrder();
        order.MarkNoShow(PickupEnd, PickupEnd);

        var result = order.UndoMark(MenuDate);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public void Given_PlacedOrder_When_UndoingMark_Then_ReturnsInvalidTransition()
    {
        var order = PlacedOrder();

        var result = order.UndoMark(MenuDate);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public void Given_CancelledOrder_When_UndoingMark_Then_ReturnsInvalidTransition()
    {
        var order = PlacedOrder();
        order.Cancel(PlacedAt, PlacedAt.AddHours(1));

        var result = order.UndoMark(MenuDate);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Theory]
    [Trait("Rule", "R27")]
    [InlineData(-1)]
    [InlineData(1)]
    public void Given_PickedUpOrderOnAnotherDay_When_UndoingMark_Then_ReturnsNotOnMenuDate(int dayOffset)
    {
        var order = PlacedOrder();
        order.MarkPickedUp(MenuDate);

        var result = order.UndoMark(MenuDate.AddDays(dayOffset));

        result.Error.Code.Should().Be("Order.NotOnMenuDate");
        order.Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public void Given_UndoneOrder_When_MarkingPickedUpAgain_Then_IsPickedUp()
    {
        var order = PlacedOrder();
        order.MarkNoShow(PickupEnd, PickupEnd);
        order.UndoMark(MenuDate);

        var result = order.MarkPickedUp(MenuDate);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public void Given_UndoneOrder_When_MarkingNoShowAgainAfterWindow_Then_IsNoShow()
    {
        var order = PlacedOrder();
        order.MarkPickedUp(MenuDate);
        order.UndoMark(MenuDate);

        var result = order.MarkNoShow(PickupEnd, PickupEnd);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.NoShow);
    }

    private static Order PlacedOrder() => Order.Place(Student, MenuDate, Noon, PlacedAt, [new(Soup, 1)]).Value;

    [Fact]
    public void Given_LocalCutoff_When_CheckingCanBeChanged_Then_Throws()
    {
        var order = PlacedOrder();

        var check = () => order.CanBeChanged(PlacedAt, DateTime.SpecifyKind(Cutoff, DateTimeKind.Local));

        check.Should().Throw<ArgumentException>().WithParameterName("cutoffUtc");
    }

    [Fact]
    public void Given_LocalCutoff_When_Cancelling_Then_Throws()
    {
        var order = PlacedOrder();

        var cancel = () => order.Cancel(PlacedAt, DateTime.SpecifyKind(Cutoff, DateTimeKind.Local));

        cancel.Should().Throw<ArgumentException>().WithParameterName("cutoffUtc");
    }

    [Fact]
    public void Given_LocalNow_When_MarkingNoShow_Then_Throws()
    {
        var order = PlacedOrder();

        var markNoShow = () => order.MarkNoShow(DateTime.SpecifyKind(PickupEnd, DateTimeKind.Local), PickupEnd);

        markNoShow.Should().Throw<ArgumentException>().WithParameterName("nowUtc");
    }
}
