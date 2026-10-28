using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Tests.DailyMenus;

/// <summary>
/// Only the guard that <see cref="DailyMenu.Update"/> makes unreachable: everything else about an entry is tested
/// through the root in <see cref="DailyMenuTests"/>.
/// </summary>
public class DailyMenuEntryTests
{
    private static readonly Guid Soup = Guid.Parse("01a10000-0000-7000-8000-000000000001");

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Given_TotalThatCanChangeTotalRefuses_When_ChangingTotalDirectly_Then_ThrowsAndKeepsTheStock(int total)
    {
        var entry = DailyMenuEntry.Create(new NewMenuEntry(Soup, 10)).Value;
        entry.Reserve(3);

        var change = () => entry.ChangeTotal(total);

        change.Should().Throw<InvalidOperationException>();
        entry.PortionsTotal.Should().Be(10);
        entry.PortionsLeft.Should().Be(7);
    }
}
