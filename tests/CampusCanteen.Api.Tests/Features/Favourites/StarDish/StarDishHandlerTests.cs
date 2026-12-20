using CampusCanteen.Api.Features.Favourites.StarDish;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.Favourites.StarDish;

[Trait("Rule", "R43")]
public sealed class StarDishHandlerTests
{
    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Soup");
    private readonly Guid _student = Guid.CreateVersion7();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Given_ADish_When_Starring_Then_AddsTheStarAndSavesOnce()
    {
        var favourites = new FakeFavouriteDishRepository();

        var result = await CreateHandler(favourites, _soup).HandleAsync(new(_student, _soup.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        favourites.Favourites.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            StudentId = _student,
            MenuItemId = _soup.Id,
            CreatedAtUtc = _clock.GetUtcNow().UtcDateTime,
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AnInactiveDish_When_Starring_Then_StarsIt()
    {
        var cake = MenuItemBuilder.Inactive("Cake");
        var favourites = new FakeFavouriteDishRepository();

        var result = await CreateHandler(favourites, cake).HandleAsync(new(_student, cake.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        favourites.Favourites.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_AlreadyStarred_When_StarringAgain_Then_ChangesNothing()
    {
        var favourites = new FakeFavouriteDishRepository(FavouriteDish.Star(_student, _soup.Id, _clock.GetUtcNow().UtcDateTime).Value);

        var result = await CreateHandler(favourites, _soup).HandleAsync(new(_student, _soup.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        favourites.Favourites.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownDish_When_Starring_Then_ReturnsNotFoundAndSavesNothing()
    {
        var favourites = new FakeFavouriteDishRepository();

        var result = await CreateHandler(favourites).HandleAsync(new(_student, _soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NotFound");
        favourites.Favourites.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_NoDish_When_Starring_Then_ReturnsMenuItemRequiredBeforeReadingAnything()
    {
        var result = await CreateHandler(new FakeFavouriteDishRepository()).HandleAsync(new(_student, Guid.Empty), CancellationToken.None);

        result.Error.Code.Should().Be("Favourite.MenuItemRequired");
    }

    [Fact]
    public async Task Given_ALostRace_When_Starring_Then_RetriesOnceAndFindsTheStar()
    {
        var favourites = new FakeFavouriteDishRepository();
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await CreateHandler(favourites, _soup).HandleAsync(new(_student, _soup.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.ResetCount.Should().Be(1);
        favourites.Favourites.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_ASaveThatFailsOtherwise_When_Starring_Then_ReturnsItWithoutRetrying()
    {
        var failure = Error.Validation("Test.Failure", "fails");
        _unitOfWork.NextSaveError = failure;

        var result = await CreateHandler(new FakeFavouriteDishRepository(), _soup).HandleAsync(new(_student, _soup.Id), CancellationToken.None);

        result.Error.Should().Be(failure);
        _unitOfWork.ResetCount.Should().Be(0);
    }

    private StarDishHandler CreateHandler(FakeFavouriteDishRepository favourites, params MenuItem[] dishes) =>
        new(favourites, new FakeMenuItemRepository(dishes), _unitOfWork, _clock.ToCanteenClock());
}
