using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Domain.Tests.MenuItems;

public class MenuItemTests
{
    private static readonly Price TenLei = Price.Create(10m).Value;

    [Fact]
    public void Given_ValidInput_When_Creating_Then_ReturnsActiveItemWithTrimmedNameAndCategory()
    {
        var name = "  Tomato soup ";

        var item = MenuItem.Create(name, " Soup ", TenLei);

        item.Value.Name.Should().Be("Tomato soup");
        item.Value.Category.Should().Be("Soup");
        item.Value.Price.Should().Be(TenLei);
        item.Value.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Given_NoCategory_When_Creating_Then_StoresAnEmptyCategory()
    {
        string? category = null;

        var item = MenuItem.Create("Tomato soup", category, TenLei);

        item.Value.Category.Should().BeEmpty();
    }

    [Fact]
    public void Given_InactiveFlag_When_Creating_Then_ItemIsInactive()
    {
        var isActive = false;

        var item = MenuItem.Create("Tomato soup", "Soup", TenLei, isActive);

        item.Value.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Given_TwoItems_When_Created_Then_EachHasItsOwnTimeOrderedVersion7Id()
    {
        var first = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;

        var second = MenuItem.Create("Pasta", "Main", TenLei).Value;

        first.Id.Version.Should().Be(7);
        second.Id.Version.Should().Be(7);
        second.Id.Should().NotBe(first.Id);
    }

    [Theory]
    [Trait("Rule", "R12")]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankName_When_Creating_Then_ReturnsNameRequired(string name)
    {
        var category = "Soup";

        var item = MenuItem.Create(name, category, TenLei);

        item.Error.Code.Should().Be("MenuItem.NameRequired");
    }

    [Fact]
    public void Given_NullPrice_When_Creating_Then_Throws()
    {
        var create = () => MenuItem.Create("Tomato soup", "Soup", null!);

        create.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_ValidInput_When_Updating_Then_ChangesNameCategoryAndPrice()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;
        var twelveLei = Price.Create(12m).Value;

        var result = item.Update(" Lentil soup ", " Starter ", twelveLei);

        result.IsSuccess.Should().BeTrue();
        item.Name.Should().Be("Lentil soup");
        item.Category.Should().Be("Starter");
        item.Price.Should().Be(twelveLei);
    }

    [Fact]
    public void Given_NoCategory_When_Updating_Then_StoresAnEmptyCategory()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;

        item.Update("Tomato soup", null, TenLei);

        item.Category.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R12")]
    public void Given_BlankName_When_Updating_Then_ReturnsNameRequiredAndKeepsTheItem()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;

        var result = item.Update("  ", "Other", Price.Create(99m).Value);

        result.Error.Code.Should().Be("MenuItem.NameRequired");
        item.Name.Should().Be("Tomato soup");
        item.Price.Should().Be(TenLei);
    }

    [Fact]
    public void Given_NullPrice_When_Updating_Then_Throws()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;

        var update = () => item.Update("Tomato soup", "Soup", null!);

        update.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, null, true)]
    [InlineData(false, null, false)]
    public void Given_ActiveState_When_SettingActive_Then_ChangesOnlyWhenAValueIsGiven(bool initial, bool? requested, bool expected)
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei, initial).Value;

        item.SetActive(requested);

        item.IsActive.Should().Be(expected);
    }
}
