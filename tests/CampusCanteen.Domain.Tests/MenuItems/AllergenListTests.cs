using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Domain.Tests.MenuItems;

public class AllergenListTests
{
    [Fact]
    [Trait("Rule", "R22")]
    public void Given_TheList_When_Reading_Then_HoldsTheEus14InTheirOrder()
    {
        var expected = new[]
        {
            "Gluten", "Crustaceans", "Eggs", "Fish", "Peanuts", "Soybeans", "Milk",
            "Nuts", "Celery", "Mustard", "Sesame", "Sulphites", "Lupin", "Molluscs",
        };

        var names = AllergenList.Names(AllergenList.All);

        names.Should().Equal(expected);
    }

    [Fact]
    [Trait("Rule", "R22")]
    public void Given_NamesInAnyCaseAndOrder_When_Parsing_Then_ReturnsTheirSet()
    {
        var names = new[] { " milk ", "GLUTEN", "Celery" };

        var allergens = AllergenList.Parse(names);

        allergens.Value.Should().Be(Allergens.Gluten | Allergens.Milk | Allergens.Celery);
    }

    [Fact]
    [Trait("Rule", "R22")]
    public void Given_ANameTwice_When_Parsing_Then_CountsItOnce()
    {
        var names = new[] { "Eggs", "eggs" };

        var allergens = AllergenList.Parse(names);

        allergens.Value.Should().Be(Allergens.Eggs);
    }

    [Theory]
    [Trait("Rule", "R22")]
    [MemberData(nameof(NoNames))]
    public void Given_NoNames_When_Parsing_Then_ReturnsNone(string?[]? names)
    {
        var input = names;

        var allergens = AllergenList.Parse(input);

        allergens.Value.Should().Be(Allergens.None);
    }

    [Theory]
    [Trait("Rule", "R22")]
    [InlineData("Shellfish")]
    [InlineData("None")]
    [InlineData("64")]
    [InlineData("")]
    [InlineData(null)]
    public void Given_ANameNotOnTheList_When_Parsing_Then_ReturnsUnknownAllergenNamingIt(string? name)
    {
        var names = new[] { "Milk", name };

        var allergens = AllergenList.Parse(names);

        allergens.Error.Code.Should().Be("MenuItem.UnknownAllergen");
        allergens.Error.Type.Should().Be(ErrorType.Validation);
        allergens.Error.Message.Should().Contain($"'{name}'");
    }

    [Fact]
    [Trait("Rule", "R22")]
    public void Given_ASetInAnyOrder_When_Naming_Then_ReturnsTheNamesInTheListsOrder()
    {
        var allergens = Allergens.Molluscs | Allergens.Gluten | Allergens.Milk;

        var names = AllergenList.Names(allergens);

        names.Should().Equal("Gluten", "Milk", "Molluscs");
    }

    [Fact]
    public void Given_None_When_Naming_Then_ReturnsAnEmptyList()
    {
        var allergens = Allergens.None;

        var names = AllergenList.Names(allergens);

        names.Should().BeEmpty();
    }

    [Theory]
    [Trait("Rule", "R22")]
    [InlineData(0, true)]
    [InlineData(0b11_1111_1111_1111, true)]
    [InlineData(1 << 14, false)]
    [InlineData(-1, false)]
    public void Given_AValue_When_CheckingIsFromList_Then_TrueOnlyForTheListsFlags(int value, bool expected)
    {
        var allergens = (Allergens)value;

        var fromList = AllergenList.IsFromList(allergens);

        fromList.Should().Be(expected);
    }

    public static TheoryData<string?[]?> NoNames() => new() { null, Array.Empty<string?>() };
}
