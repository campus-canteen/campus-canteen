using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Tests.DailyMenus;

/// <summary>R29 (D61): the most portions of a dish one order may hold.</summary>
public partial class DailyMenuTests
{
    [Theory]
    [Trait("Rule", "R29")]
    [InlineData(5, 20, 1)]
    [InlineData(10, 20, 2)]
    [InlineData(14, 20, 2)]
    [InlineData(40, 20, 8)]
    [InlineData(4, 20, 1)]
    [InlineData(1, 1, 1)]
    [InlineData(10, 100, 10)]
    public void Given_PortionsCooked_When_AskingMaxPerOrder_Then_IsTheShareRoundedDownAndAtLeastOne(int total, int percent, int expected)
    {
        var menu = DailyMenu.Publish(Today, [Entry(Soup, total)], [Slot(Noon, 20)], Today).Value;

        var max = menu.Entries.Single().MaxPerOrder(percent);

        max.Should().Be(expected);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public void Given_PortionsChangedByTheManager_When_AskingMaxPerOrder_Then_FollowsTheNewTotal()
    {
        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10)], [Slot(Noon, 20)], Today).Value;
        menu.Update([Entry(Soup, 40)], [Slot(Noon, 20)]);

        var max = menu.Entries.Single().MaxPerOrder(20);

        max.Should().Be(8);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public void Given_EachDishAtItsShare_When_CheckingShare_Then_Succeeds()
    {
        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10), Entry(Pasta, 40)], [Slot(Noon, 20)], Today).Value;

        var result = menu.CheckShare([(Soup, 2), (Pasta, 8)], 20);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R29")]
    public void Given_ADishAboveItsShare_When_CheckingShare_Then_ReturnsTooManyPortionsNamingTheDishAndLimit()
    {
        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10), Entry(Pasta, 40)], [Slot(Noon, 20)], Today).Value;

        var result = menu.CheckShare([(Soup, 2), (Pasta, 9)], 20);

        result.Error.Code.Should().Be("Order.TooManyPortions");
        result.Error.Type.Should().Be(ErrorType.BusinessRule);
        result.Error.Message.Should().Contain(Pasta.ToString()).And.Contain("at most 8");
    }

    [Fact]
    [Trait("Rule", "R29")]
    public void Given_ADishNotOnTheMenu_When_CheckingShare_Then_LeavesItToTheMenusOwnCheck()
    {
        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10)], [Slot(Noon, 20)], Today).Value;

        var result = menu.CheckShare([(Pasta, 50)], 20);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R29")]
    public void Given_ADishAboveItsShare_When_CheckingShare_Then_ChangesNoStock()
    {
        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10)], [Slot(Noon, 20)], Today).Value;

        menu.CheckShare([(Soup, 3)], 20);

        menu.Entries.Single().PortionsLeft.Should().Be(10);
    }

    [Fact]
    public void Given_NoLines_When_CheckingShare_Then_Throws()
    {
        var menu = DailyMenu.Publish(Today, [Entry(Soup, 10)], [Slot(Noon, 20)], Today).Value;

        var check = () => menu.CheckShare(null!, 20);

        check.Should().Throw<ArgumentNullException>();
    }
}
