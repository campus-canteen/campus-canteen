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
    public void Given_ANewDish_When_Creating_Then_ItIsActive()
    {
        var name = "Tomato soup";

        var item = MenuItem.Create(name, "Soup", TenLei);

        item.Value.IsActive.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R21")]
    [Trait("Rule", "R22")]
    public void Given_DescriptionAndAllergens_When_Creating_Then_StoresThemWithTheDescriptionTrimmed()
    {
        var allergens = Allergens.Gluten | Allergens.Milk;

        var item = MenuItem.Create("Apple pie", "Dessert", TenLei, description: "  Apples in a butter crust ", allergens: allergens);

        item.Value.Description.Should().Be("Apples in a butter crust");
        item.Value.Allergens.Should().Be(Allergens.Gluten | Allergens.Milk);
    }

    [Theory]
    [Trait("Rule", "R21")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Given_NoDescriptionOrAllergens_When_Creating_Then_StoresAnEmptyDescriptionAndNoAllergens(string? description)
    {
        var name = "Tomato soup";

        var item = MenuItem.Create(name, "Soup", TenLei, description: description);

        item.Value.Description.Should().BeEmpty();
        item.Value.Allergens.Should().Be(Allergens.None);
    }

    [Fact]
    [Trait("Rule", "R21")]
    public void Given_DescriptionOf300CharactersAfterTrimming_When_Creating_Then_Succeeds()
    {
        var description = "  " + new string('a', MenuItem.DescriptionMaxLength) + "  ";

        var item = MenuItem.Create("Tomato soup", "Soup", TenLei, description: description);

        item.Value.Description.Should().HaveLength(300);
    }

    [Fact]
    [Trait("Rule", "R21")]
    public void Given_DescriptionOf301Characters_When_Creating_Then_ReturnsDescriptionTooLong()
    {
        var description = new string('a', MenuItem.DescriptionMaxLength + 1);

        var item = MenuItem.Create("Tomato soup", "Soup", TenLei, description: description);

        item.Error.Code.Should().Be("MenuItem.DescriptionTooLong");
        item.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    [Trait("Rule", "R22")]
    public void Given_AFlagOutsideTheList_When_Creating_Then_ReturnsUnknownAllergen()
    {
        var allergens = Allergens.Milk | (Allergens)(1 << 14);

        var item = MenuItem.Create("Tomato soup", "Soup", TenLei, allergens: allergens);

        item.Error.Code.Should().Be("MenuItem.UnknownAllergen");
        item.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    [Trait("Rule", "R21")]
    public void Given_DescriptionTooLong_When_Updating_Then_ReturnsDescriptionTooLongAndKeepsTheItem()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei, description: "Tomatoes", allergens: Allergens.Celery).Value;

        var result = item.Update("Lentil soup", "Soup", TenLei, new string('a', 301), Allergens.None);

        result.Error.Code.Should().Be("MenuItem.DescriptionTooLong");
        item.Name.Should().Be("Tomato soup");
        item.Description.Should().Be("Tomatoes");
        item.Allergens.Should().Be(Allergens.Celery);
    }

    [Fact]
    [Trait("Rule", "R22")]
    public void Given_AFlagOutsideTheList_When_Updating_Then_ReturnsUnknownAllergenAndKeepsTheItem()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei, allergens: Allergens.Celery).Value;

        var result = item.Update("Tomato soup", "Soup", TenLei, null, (Allergens)(1 << 20));

        result.Error.Code.Should().Be("MenuItem.UnknownAllergen");
        item.Allergens.Should().Be(Allergens.Celery);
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
    public void Given_ValidInput_When_Updating_Then_ChangesEveryDetail()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;
        var twelveLei = Price.Create(12m).Value;

        var result = item.Update(" Lentil soup ", " Starter ", twelveLei, " Red lentils ", Allergens.Celery);

        result.IsSuccess.Should().BeTrue();
        item.Name.Should().Be("Lentil soup");
        item.Category.Should().Be("Starter");
        item.Price.Should().Be(twelveLei);
        item.Description.Should().Be("Red lentils");
        item.Allergens.Should().Be(Allergens.Celery);
    }

    [Fact]
    public void Given_NoCategory_When_Updating_Then_StoresAnEmptyCategory()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;

        item.Update("Tomato soup", null, TenLei, null, Allergens.None);

        item.Category.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R12")]
    public void Given_BlankName_When_Updating_Then_ReturnsNameRequiredAndKeepsTheItem()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;

        var result = item.Update("  ", "Other", Price.Create(99m).Value, "Other", Allergens.Milk);

        result.Error.Code.Should().Be("MenuItem.NameRequired");
        item.Name.Should().Be("Tomato soup");
        item.Price.Should().Be(TenLei);
        item.Allergens.Should().Be(Allergens.None);
    }

    [Fact]
    public void Given_NullPrice_When_Updating_Then_Throws()
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;

        var update = () => item.Update("Tomato soup", "Soup", null!, null, Allergens.None);

        update.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, null, true)]
    [InlineData(false, null, false)]
    public void Given_ActiveState_When_SettingActive_Then_ChangesOnlyWhenAValueIsGiven(bool initial, bool? requested, bool expected)
    {
        var item = MenuItem.Create("Tomato soup", "Soup", TenLei).Value;
        item.SetActive(initial);

        item.SetActive(requested);

        item.IsActive.Should().Be(expected);
    }
}
