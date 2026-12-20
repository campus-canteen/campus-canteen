using CampusCanteen.Domain.Favourites;

namespace CampusCanteen.Domain.Tests.Favourites;

/// <summary>R43: the shape of a star; whether the dish exists is the handler's.</summary>
public class FavouriteDishTests
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    [Fact]
    [Trait("Rule", "R43")]
    public void Given_AStudentAndADish_When_Starring_Then_MakesTheStar()
    {
        var student = Guid.CreateVersion7();
        var dish = Guid.CreateVersion7();

        var favourite = FavouriteDish.Star(student, dish, Now).Value;

        favourite.Id.Should().NotBeEmpty();
        favourite.StudentId.Should().Be(student);
        favourite.MenuItemId.Should().Be(dish);
        favourite.CreatedAtUtc.Should().Be(Now);
    }

    [Theory]
    [MemberData(nameof(MissingValues))]
    [Trait("Rule", "R43")]
    public void Given_AMissingValue_When_Starring_Then_ReturnsItsError(Guid student, Guid dish, string code)
    {
        var result = FavouriteDish.Star(student, dish, Now);

        result.Error.Code.Should().Be(code);
    }

    [Theory]
    [MemberData(nameof(MissingValues))]
    [Trait("Rule", "R43")]
    public void Given_AMissingValue_When_Checking_Then_ReturnsItsError(Guid student, Guid dish, string code)
    {
        var result = FavouriteDish.CanStar(student, dish);

        result.Error.Code.Should().Be(code);
    }

    [Fact]
    public void Given_BothValues_When_Checking_Then_Succeeds()
    {
        var result = FavouriteDish.CanStar(Guid.CreateVersion7(), Guid.CreateVersion7());

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_ALocalInstant_When_Starring_Then_Throws()
    {
        var star = () => FavouriteDish.Star(Guid.CreateVersion7(), Guid.CreateVersion7(), DateTime.SpecifyKind(Now, DateTimeKind.Local));

        star.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_TheErrors_When_Read_Then_AreValidations()
    {
        FavouriteErrors.StudentRequired.Type.Should().Be(ErrorType.Validation);
        FavouriteErrors.MenuItemRequired.Type.Should().Be(ErrorType.Validation);
    }

    public static TheoryData<Guid, Guid, string> MissingValues() => new()
    {
        { Guid.Empty, Guid.CreateVersion7(), "Favourite.StudentRequired" },
        { Guid.CreateVersion7(), Guid.Empty, "Favourite.MenuItemRequired" },
        { Guid.Empty, Guid.Empty, "Favourite.StudentRequired" },
    };
}
