using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Tests.DailyMenus;

/// <summary>Updating a menu: in place, all-or-nothing, never below or without what is ordered (R14).</summary>
public partial class DailyMenuTests
{
    private static readonly TimeOnly HalfPast = new(12, 30);

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_ReservedDish_When_ChangingItsTotal_Then_KeepsTheSameEntryAndItsReservations()
    {
        var menu = TwoDishMenu();
        menu.ReservePortions(Soup, 3);
        var soupEntry = menu.Entries[0];

        var result = menu.Update([Entry(Soup, 20), Entry(Pasta, 5)], [Slot(Noon, 20), Slot(QuarterPast, 20)]);

        result.IsSuccess.Should().BeTrue();
        menu.Entries[0].Should().BeSameAs(soupEntry);
        soupEntry.PortionsTotal.Should().Be(20);
        soupEntry.PortionsLeft.Should().Be(17);
    }

    [Fact]
    public void Given_NewDishAndNewSlot_When_Updating_Then_AddsThemWithFullStock()
    {
        var menu = Menu(Entry(Soup, 10));

        var result = menu.Update([Entry(Soup, 10), Entry(Pasta, 6)], [Slot(Noon, 20), Slot(HalfPast, 8)]);

        result.IsSuccess.Should().BeTrue();
        menu.Entries.Should().HaveCount(2);
        menu.Entries[1].MenuItemId.Should().Be(Pasta);
        menu.Entries[1].PortionsLeft.Should().Be(6);
        menu.Slots.Should().HaveCount(2);
        menu.Slots[1].Capacity.Should().Be(8);
    }

    [Fact]
    public void Given_DishAndSlotWithoutOrders_When_LeftOut_Then_TheyAreDropped()
    {
        var menu = TwoDishMenu();

        var result = menu.Update([Entry(Soup, 10)], [Slot(Noon, 20)]);

        result.IsSuccess.Should().BeTrue();
        menu.Entries.Should().ContainSingle().Which.MenuItemId.Should().Be(Soup);
        menu.Slots.Should().ContainSingle().Which.Window.Start.Should().Be(Noon);
    }

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_BookedSlot_When_ChangingItsEndAndCapacity_Then_KeepsTheSameSlotAndItsBookings()
    {
        var menu = TwoDishMenu();
        menu.BookSlot(Noon);
        var noonSlot = menu.Slots[0];
        var newSlot = new NewPickupSlot(Noon, new TimeOnly(12, 20), 30);

        var result = menu.Update([Entry(Soup, 10), Entry(Pasta, 5)], [newSlot, Slot(QuarterPast, 20)]);

        result.IsSuccess.Should().BeTrue();
        menu.Slots[0].Should().BeSameAs(noonSlot);
        noonSlot.Window.End.Should().Be(new TimeOnly(12, 20));
        noonSlot.Capacity.Should().Be(30);
        noonSlot.Booked.Should().Be(1);
    }

    [Fact]
    public void Given_NoDishes_When_Updating_Then_ReturnsEmptyEntries()
    {
        var menu = TwoDishMenu();
        NewMenuEntry[] entries = [];

        var result = menu.Update(entries, [Slot(Noon, 20)]);

        result.Error.Code.Should().Be("DailyMenu.EmptyEntries");
    }

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_ReservedDish_When_LeftOut_Then_ReturnsInUse()
    {
        var menu = TwoDishMenu();
        menu.ReservePortions(Pasta, 1);

        var result = menu.Update([Entry(Soup, 10)], [Slot(Noon, 20), Slot(QuarterPast, 20)]);

        result.Error.Code.Should().Be("DailyMenu.InUse");
        menu.Entries.Should().HaveCount(2);
    }

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_BookedSlot_When_LeftOut_Then_ReturnsInUse()
    {
        var menu = TwoDishMenu();
        menu.ReservePortions(Soup, 1);
        menu.BookSlot(QuarterPast);

        var result = menu.Update([Entry(Soup, 10), Entry(Pasta, 5)], [Slot(Noon, 20)]);

        result.Error.Code.Should().Be("DailyMenu.InUse");
        menu.Slots.Should().HaveCount(2);
    }

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_ReservedDish_When_SettingTotalBelowReserved_Then_ReturnsBelowReservedAndKeepsTheStock()
    {
        var menu = TwoDishMenu();
        menu.ReservePortions(Soup, 4);

        var result = menu.Update([Entry(Soup, 3), Entry(Pasta, 5)], [Slot(Noon, 20), Slot(QuarterPast, 20)]);

        result.Error.Code.Should().Be("DailyMenu.BelowReserved");
        menu.Entries[0].PortionsTotal.Should().Be(10);
        menu.Entries[0].PortionsLeft.Should().Be(6);
    }

    [Fact]
    public void Given_DishOnTheMenu_When_SettingItsTotalToZero_Then_ReturnsInvalidPortions()
    {
        var menu = TwoDishMenu();

        var result = menu.Update([Entry(Soup, 0), Entry(Pasta, 5)], [Slot(Noon, 20), Slot(QuarterPast, 20)]);

        result.Error.Code.Should().Be("DailyMenu.InvalidPortions");
    }

    [Fact]
    public void Given_NewDishWithZeroPortions_When_Updating_Then_ReturnsInvalidPortions()
    {
        var menu = Menu(Entry(Soup, 10));

        var result = menu.Update([Entry(Soup, 10), Entry(Pasta, 0)], [Slot(Noon, 20)]);

        result.Error.Code.Should().Be("DailyMenu.InvalidPortions");
        menu.Entries.Should().ContainSingle();
    }

    [Fact]
    public void Given_NewSlotWithZeroCapacity_When_Updating_Then_ReturnsInvalidCapacity()
    {
        var menu = Menu(Entry(Soup, 10));

        var result = menu.Update([Entry(Soup, 10)], [Slot(Noon, 20), Slot(HalfPast, 0)]);

        result.Error.Code.Should().Be("PickupSlot.InvalidCapacity");
    }

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_BookedSlot_When_SettingCapacityBelowBookings_Then_ReturnsBelowReserved()
    {
        var menu = Menu(Entry(Soup, 10), Slot(Noon, 5));
        menu.BookSlot(Noon);
        menu.BookSlot(Noon);

        var result = menu.Update([Entry(Soup, 10)], [Slot(Noon, 1)]);

        result.Error.Code.Should().Be("DailyMenu.BelowReserved");
        menu.Slots[0].Capacity.Should().Be(5);
    }

    [Fact]
    public void Given_SlotOnTheMenu_When_GivingItAnInvalidWindow_Then_ReturnsInvalidWindow()
    {
        var menu = Menu(Entry(Soup, 10), Slot(Noon, 5));
        var invalid = new NewPickupSlot(Noon, Noon, 5);

        var result = menu.Update([Entry(Soup, 10)], [invalid]);

        result.Error.Code.Should().Be("PickupWindow.Invalid");
    }

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_ValidChangeFollowedByAnInvalidOne_When_Updating_Then_NothingChanges()
    {
        var menu = TwoDishMenu();

        var result = menu.Update([Entry(Soup, 25), Entry(Pasta, 5)], [Slot(Noon, 99), Slot(QuarterPast, 0)]);

        result.IsFailure.Should().BeTrue();
        menu.Entries[0].PortionsTotal.Should().Be(10);
        menu.Slots[0].Capacity.Should().Be(20);
    }

    [Fact]
    public void Given_NullEntries_When_Updating_Then_Throws()
    {
        var menu = TwoDishMenu();

        var update = () => menu.Update(null!, [Slot(Noon, 20)]);

        update.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_NullSlots_When_Updating_Then_Throws()
    {
        var menu = TwoDishMenu();

        var update = () => menu.Update([Entry(Soup, 10)], null!);

        update.Should().Throw<ArgumentNullException>();
    }

    private static DailyMenu TwoDishMenu() =>
        DailyMenu.Publish(Today.AddDays(1), [Entry(Soup, 10), Entry(Pasta, 5)], [Slot(Noon, 20), Slot(QuarterPast, 20)], Today).Value;

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_ReservedDish_When_TotalEqualsWhatIsReserved_Then_Succeeds()
    {
        var menu = TwoDishMenu();
        menu.ReservePortions(Soup, 3);

        var result = menu.Update([Entry(Soup, 3), Entry(Pasta, 5)], [Slot(Noon, 20), Slot(QuarterPast, 20)]);

        result.IsSuccess.Should().BeTrue();
        menu.Entries[0].PortionsLeft.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R14")]
    public void Given_BookedSlot_When_CapacityEqualsWhatIsBooked_Then_Succeeds()
    {
        var menu = TwoDishMenu();
        menu.BookSlot(Noon);
        menu.BookSlot(Noon);

        var result = menu.Update([Entry(Soup, 10), Entry(Pasta, 5)], [Slot(Noon, 2), Slot(QuarterPast, 20)]);

        result.IsSuccess.Should().BeTrue();
        menu.Slots[0].Capacity.Should().Be(2);
    }
}
