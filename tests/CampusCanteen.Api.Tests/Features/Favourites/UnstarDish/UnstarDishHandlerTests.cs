using CampusCanteen.Api.Features.Favourites.UnstarDish;
using CampusCanteen.Domain.Favourites;

namespace CampusCanteen.Api.Tests.Features.Favourites.UnstarDish;

[Trait("Rule", "R43")]
public sealed class UnstarDishHandlerTests
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly Guid _student = Guid.CreateVersion7();
    private readonly Guid _soup = Guid.CreateVersion7();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Given_AStar_When_Unstarring_Then_RemovesOnlyThatStarAndSaves()
    {
        var other = FavouriteDish.Star(_student, Guid.CreateVersion7(), Now).Value;
        var favourites = new FakeFavouriteDishRepository(FavouriteDish.Star(_student, _soup, Now).Value, other);

        var result = await new UnstarDishHandler(favourites, _unitOfWork).HandleAsync(new(_student, _soup), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        favourites.Favourites.Should().Equal(other);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_NotStarred_When_Unstarring_Then_Succeeds()
    {
        var handler = new UnstarDishHandler(new FakeFavouriteDishRepository(), _unitOfWork);

        var result = await handler.HandleAsync(new(_student, _soup), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Given_NoDish_When_Unstarring_Then_ReturnsMenuItemRequiredAndSavesNothing()
    {
        var handler = new UnstarDishHandler(new FakeFavouriteDishRepository(), _unitOfWork);

        var result = await handler.HandleAsync(new(_student, Guid.Empty), CancellationToken.None);

        result.Error.Code.Should().Be("Favourite.MenuItemRequired");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_ALostRace_When_Unstarring_Then_RetriesOnceAndSucceeds()
    {
        var favourites = new FakeFavouriteDishRepository(FavouriteDish.Star(_student, _soup, Now).Value);
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await new UnstarDishHandler(favourites, _unitOfWork).HandleAsync(new(_student, _soup), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
        favourites.Favourites.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ASaveThatFailsOtherwise_When_Unstarring_Then_ReturnsItWithoutRetrying()
    {
        var failure = Error.Validation("Test.Failure", "fails");
        _unitOfWork.NextSaveError = failure;

        var result = await new UnstarDishHandler(new FakeFavouriteDishRepository(), _unitOfWork).HandleAsync(new(_student, _soup), CancellationToken.None);

        result.Error.Should().Be(failure);
        _unitOfWork.ResetCount.Should().Be(0);
    }
}
