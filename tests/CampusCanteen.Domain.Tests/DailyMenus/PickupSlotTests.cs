using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Tests.DailyMenus;

/// <summary>
/// Only the guard that <see cref="DailyMenu.Update"/> makes unreachable: everything else about a slot is tested
/// through the root in <see cref="DailyMenuTests"/>.
/// </summary>
public class PickupSlotTests
{
    private static readonly TimeOnly Noon = new(12, 0);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Given_CapacityThatCanChangeRefuses_When_ChangingDirectly_Then_ThrowsAndKeepsTheSlot(int capacity)
    {
        var slot = PickupSlot.Create(new NewPickupSlot(Noon, Noon.AddMinutes(15), 5)).Value;
        slot.Book();
        slot.Book();
        var window = slot.Window;

        var change = () => slot.Change(PickupWindow.Create(Noon, Noon.AddMinutes(30)).Value, capacity);

        change.Should().Throw<InvalidOperationException>();
        slot.Capacity.Should().Be(5);
        slot.Window.Should().Be(window);
    }

    [Fact]
    public void Given_NoWindow_When_ChangingDirectly_Then_Throws()
    {
        var slot = PickupSlot.Create(new NewPickupSlot(Noon, Noon.AddMinutes(15), 5)).Value;

        var change = () => slot.Change(null!, 5);

        change.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_NoCapacityAndNothingBooked_When_ChangingDirectly_Then_Throws()
    {
        var slot = PickupSlot.Create(new NewPickupSlot(Noon, Noon.AddMinutes(15), 5)).Value;

        var change = () => slot.Change(PickupWindow.Create(Noon, Noon.AddMinutes(30)).Value, 0);

        change.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Given_CapacityEqualToWhatIsBooked_When_ChangingDirectly_Then_KeepsTheBookings()
    {
        var slot = PickupSlot.Create(new NewPickupSlot(Noon, Noon.AddMinutes(15), 5)).Value;
        slot.Book();
        slot.Book();

        slot.Change(PickupWindow.Create(Noon, Noon.AddMinutes(30)).Value, 2);

        slot.Capacity.Should().Be(2);
        slot.Booked.Should().Be(2);
    }
}
