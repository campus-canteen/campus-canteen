using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Tests.DailyMenus;

/// <summary>Publishing, stock and slots. Updates are in <c>DailyMenuTests.Update.cs</c>.</summary>
public partial class DailyMenuTests
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly Guid Soup = Guid.Parse("01a10000-0000-7000-8000-000000000001");
    private static readonly Guid Pasta = Guid.Parse("01a10000-0000-7000-8000-000000000002");
    private static readonly TimeOnly Noon = new(12, 0);
    private static readonly TimeOnly QuarterPast = new(12, 15);

    [Fact]
    [Trait("Rule", "R9")]
    public void Given_ValidInput_When_Publishing_Then_CreatesTheMenuWithFullStockAndEmptySlots()
    {
        var date = Today.AddDays(1);

        var menu = DailyMenu.Publish(date, [Entry(Soup, 10), Entry(Pasta, 5)], [Slot(Noon, 20)], Today);

        menu.Value.Date.Should().Be(date);
        menu.Value.Id.Version.Should().Be(7);
        menu.Value.Entries.Should().HaveCount(2);
        menu.Value.Entries[0].PortionsLeft.Should().Be(10);
        menu.Value.Entries[0].Id.Version.Should().Be(7);
        menu.Value.Slots.Should().ContainSingle().Which.Booked.Should().Be(0);
        menu.Value.Slots[0].Id.Version.Should().Be(7);
        menu.Value.HasOrders.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R9")]
    public void Given_Today_When_Publishing_Then_Succeeds()
    {
        var date = Today;

        var menu = DailyMenu.Publish(date, [Entry(Soup, 10)], [Slot(Noon, 20)], Today);

        menu.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R9")]
    public void Given_NoDate_When_Publishing_Then_ReturnsDateRequired()
    {
        var date = default(DateOnly);

        var menu = DailyMenu.Publish(date, [Entry(Soup, 10)], [Slot(Noon, 20)], Today);

        menu.Error.Code.Should().Be("DailyMenu.DateRequired");
    }

    [Fact]
    [Trait("Rule", "R9")]
    public void Given_PastDate_When_Publishing_Then_ReturnsDateInPast()
    {
        var yesterday = Today.AddDays(-1);

        var menu = DailyMenu.Publish(yesterday, [Entry(Soup, 10)], [Slot(Noon, 20)], Today);

        menu.Error.Code.Should().Be("DailyMenu.DateInPast");
    }

    [Fact]
    public void Given_NoDishes_When_Publishing_Then_ReturnsEmptyEntries()
    {
        NewMenuEntry[] entries = [];

        var menu = DailyMenu.Publish(Today, entries, [Slot(Noon, 20)], Today);

        menu.Error.Code.Should().Be("DailyMenu.EmptyEntries");
    }

    [Fact]
    public void Given_NoSlots_When_Publishing_Then_ReturnsEmptySlots()
    {
        NewPickupSlot[] slots = [];

        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10)], slots, Today);

        menu.Error.Code.Should().Be("DailyMenu.EmptySlots");
    }

    [Fact]
    public void Given_SameDishTwice_When_Publishing_Then_ReturnsDuplicateItem()
    {
        NewMenuEntry[] entries = [Entry(Soup, 10), Entry(Soup, 5)];

        var menu = DailyMenu.Publish(Today, entries, [Slot(Noon, 20)], Today);

        menu.Error.Code.Should().Be("DailyMenu.DuplicateItem");
    }

    [Fact]
    public void Given_TwoSlotsWithTheSameStart_When_Publishing_Then_ReturnsDuplicateSlot()
    {
        NewPickupSlot[] slots = [Slot(Noon, 20), Slot(Noon, 10)];

        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10)], slots, Today);

        menu.Error.Code.Should().Be("DailyMenu.DuplicateSlot");
    }

    [Fact]
    public void Given_EmptyMenuItemId_When_Publishing_Then_ReturnsMenuItemRequired()
    {
        var entry = Entry(Guid.Empty, 10);

        var menu = DailyMenu.Publish(Today, [entry], [Slot(Noon, 20)], Today);

        menu.Error.Code.Should().Be("DailyMenu.MenuItemRequired");
    }

    [Theory]
    [Trait("Rule", "R9")]
    [InlineData(0)]
    [InlineData(-5)]
    public void Given_PortionsNotAboveZero_When_Publishing_Then_ReturnsInvalidPortions(int portions)
    {
        var entry = Entry(Soup, portions);

        var menu = DailyMenu.Publish(Today, [entry], [Slot(Noon, 20)], Today);

        menu.Error.Code.Should().Be("DailyMenu.InvalidPortions");
    }

    [Fact]
    public void Given_SlotEndingBeforeItStarts_When_Publishing_Then_ReturnsInvalidWindow()
    {
        var slot = new NewPickupSlot(QuarterPast, Noon, 20);

        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10)], [slot], Today);

        menu.Error.Code.Should().Be("PickupWindow.Invalid");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_CapacityNotAboveZero_When_Publishing_Then_ReturnsInvalidCapacity(int capacity)
    {
        var slot = Slot(Noon, capacity);

        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10)], [slot], Today);

        menu.Error.Code.Should().Be("PickupSlot.InvalidCapacity");
    }

    [Fact]
    public void Given_NullEntries_When_Publishing_Then_Throws()
    {
        var publish = () => DailyMenu.Publish(Today, null!, [Slot(Noon, 20)], Today);

        publish.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_NullSlots_When_Publishing_Then_Throws()
    {
        var publish = () => DailyMenu.Publish(Today, [Entry(Soup, 10)], null!, Today);

        publish.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    [Trait("Rule", "R4")]
    public void Given_EnoughPortions_When_Reserving_Then_LowersPortionsLeftAndTheMenuHasOrders()
    {
        var menu = Menu(Entry(Soup, 10));

        var result = menu.ReservePortions(Soup, 3);

        result.IsSuccess.Should().BeTrue();
        menu.Entries[0].PortionsLeft.Should().Be(7);
        menu.Entries[0].PortionsReserved.Should().Be(3);
        menu.HasOrders.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R4")]
    public void Given_MorePortionsThanLeft_When_Reserving_Then_ReturnsSoldOutAndKeepsTheStock()
    {
        var menu = Menu(Entry(Soup, 2));

        var result = menu.ReservePortions(Soup, 3);

        result.Error.Code.Should().Be("DailyMenu.SoldOut");
        menu.Entries[0].PortionsLeft.Should().Be(2);
    }

    [Theory]
    [Trait("Rule", "R4")]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_QuantityNotAboveZero_When_Reserving_Then_ReturnsInvalidQuantity(int quantity)
    {
        var menu = Menu(Entry(Soup, 10));

        var result = menu.ReservePortions(Soup, quantity);

        result.Error.Code.Should().Be("DailyMenu.InvalidQuantity");
    }

    [Fact]
    public void Given_DishNotOnTheMenu_When_Reserving_Then_ReturnsItemNotOnMenu()
    {
        var menu = Menu(Entry(Soup, 10));

        var result = menu.ReservePortions(Pasta, 1);

        result.Error.Code.Should().Be("DailyMenu.ItemNotOnMenu");
    }

    [Fact]
    [Trait("Rule", "R8")]
    public void Given_ReservedPortions_When_Releasing_Then_GivesThemBack()
    {
        var menu = Menu(Entry(Soup, 10));
        menu.ReservePortions(Soup, 4);

        var result = menu.ReleasePortions(Soup, 4);

        result.IsSuccess.Should().BeTrue();
        menu.Entries[0].PortionsLeft.Should().Be(10);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public void Given_MoreThanReserved_When_Releasing_Then_ReturnsReleaseExceedsReservedAndKeepsTheStock()
    {
        var menu = Menu(Entry(Soup, 10));
        menu.ReservePortions(Soup, 2);

        var result = menu.ReleasePortions(Soup, 3);

        result.Error.Code.Should().Be("DailyMenu.ReleaseExceedsReserved");
        menu.Entries[0].PortionsLeft.Should().Be(8);
    }

    [Fact]
    public void Given_QuantityNotAboveZero_When_Releasing_Then_ReturnsInvalidQuantity()
    {
        var menu = Menu(Entry(Soup, 10));

        var result = menu.ReleasePortions(Soup, 0);

        result.Error.Code.Should().Be("DailyMenu.InvalidQuantity");
    }

    [Fact]
    public void Given_DishNotOnTheMenu_When_Releasing_Then_ReturnsItemNotOnMenu()
    {
        var menu = Menu(Entry(Soup, 10));

        var result = menu.ReleasePortions(Pasta, 1);

        result.Error.Code.Should().Be("DailyMenu.ItemNotOnMenu");
    }

    [Fact]
    [Trait("Rule", "R3")]
    public void Given_FreePlaces_When_BookingASlot_Then_CountsTheBookingAndTheMenuHasOrders()
    {
        var menu = Menu(Entry(Soup, 10), Slot(Noon, 2));

        var result = menu.BookSlot(Noon);

        result.IsSuccess.Should().BeTrue();
        menu.Slots[0].Booked.Should().Be(1);
        menu.HasOrders.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R3")]
    public void Given_FullSlot_When_BookingIt_Then_ReturnsSlotFull()
    {
        var menu = Menu(Entry(Soup, 10), Slot(Noon, 1));
        menu.BookSlot(Noon);

        var result = menu.BookSlot(Noon);

        result.Error.Code.Should().Be("PickupSlot.Full");
        menu.Slots[0].Booked.Should().Be(1);
    }

    [Fact]
    public void Given_UnknownStart_When_BookingASlot_Then_ReturnsSlotNotFound()
    {
        var menu = Menu(Entry(Soup, 10), Slot(Noon, 2));

        var result = menu.BookSlot(QuarterPast);

        result.Error.Code.Should().Be("PickupSlot.NotFound");
    }

    [Fact]
    [Trait("Rule", "R8")]
    public void Given_BookedSlot_When_ReleasingIt_Then_FreesThePlace()
    {
        var menu = Menu(Entry(Soup, 10), Slot(Noon, 2));
        menu.BookSlot(Noon);

        var result = menu.ReleaseSlot(Noon);

        result.IsSuccess.Should().BeTrue();
        menu.Slots[0].Booked.Should().Be(0);
    }

    [Fact]
    public void Given_SlotWithoutBookings_When_ReleasingIt_Then_ReturnsSlotNotBooked()
    {
        var menu = Menu(Entry(Soup, 10), Slot(Noon, 2));

        var result = menu.ReleaseSlot(Noon);

        result.Error.Code.Should().Be("PickupSlot.NotBooked");
    }

    [Fact]
    public void Given_UnknownStart_When_ReleasingASlot_Then_ReturnsSlotNotFound()
    {
        var menu = Menu(Entry(Soup, 10), Slot(Noon, 2));

        var result = menu.ReleaseSlot(QuarterPast);

        result.Error.Code.Should().Be("PickupSlot.NotFound");
    }

    private static NewMenuEntry Entry(Guid dish, int portions) => new(dish, portions);

    private static NewPickupSlot Slot(TimeOnly start, int capacity) => new(start, start.AddMinutes(15), capacity);

    private static DailyMenu Menu(NewMenuEntry entry) => Menu(entry, Slot(Noon, 20));

    private static DailyMenu Menu(NewMenuEntry entry, NewPickupSlot slot) =>
        DailyMenu.Publish(Today.AddDays(1), [entry], [slot], Today).Value;
}
