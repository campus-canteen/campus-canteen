using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Tests.DailyMenus;

public class PickupWindowTests
{
    [Fact]
    public void Given_StartBeforeEnd_When_Creating_Then_KeepsBothTimes()
    {
        var start = new TimeOnly(12, 0);

        var window = PickupWindow.Create(start, new TimeOnly(12, 15));

        window.Value.Start.Should().Be(start);
        window.Value.End.Should().Be(new TimeOnly(12, 15));
    }

    [Theory]
    [InlineData(12, 0, 12, 0)]
    [InlineData(12, 15, 12, 0)]
    public void Given_StartNotBeforeEnd_When_Creating_Then_ReturnsInvalidWindow(int startHour, int startMinute, int endHour, int endMinute)
    {
        var start = new TimeOnly(startHour, startMinute);

        var window = PickupWindow.Create(start, new TimeOnly(endHour, endMinute));

        window.Error.Code.Should().Be("PickupWindow.Invalid");
    }
}
