using CampusCanteen.Api.Features.Orders.RateOrderDishes;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Ratings;

namespace CampusCanteen.Api.Tests.Features.Orders.RateOrderDishes;

public sealed class RateOrderDishesHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Guid _soupId = MenuItemBuilder.Active("Soup").Id;
    private readonly FakeDishRatingRepository _ratings = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_OwnPickedUpOrder_When_Rating_Then_AddsTheRatingStampedNowAndSavesOnce()
    {
        var order = PickedUpOrder();
        var handler = CreateHandler(order);

        var result = await handler.HandleAsync(Command(order, new NewDishRating(_soupId, true)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _ratings.Ratings.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            OrderId = order.Id,
            order.StudentId,
            MenuItemId = _soupId,
            Liked = true,
            RatedAtUtc = _clock.GetUtcNow().UtcDateTime,
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_ADishRatedBefore_When_RatingItAgain_Then_ChangesTheRatingAndAddsNone()
    {
        var order = PickedUpOrder();
        var handler = CreateHandler(order);
        await handler.HandleAsync(Command(order, new NewDishRating(_soupId, true)), CancellationToken.None);

        var result = await handler.HandleAsync(Command(order, new NewDishRating(_soupId, false)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _ratings.Ratings.Should().ContainSingle().Which.Liked.Should().BeFalse();
        _unitOfWork.SaveCount.Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_SevenDaysAfterTheMenuDate_When_Rating_Then_Succeeds()
    {
        var order = PickedUpOrder();
        _clock.Advance(TimeSpan.FromDays(7));
        var handler = CreateHandler(order);

        var result = await handler.HandleAsync(Command(order, new NewDishRating(_soupId, true)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_EightDaysAfterTheMenuDate_When_Rating_Then_ReturnsRatingClosedAndSavesNothing()
    {
        var order = PickedUpOrder();
        _clock.Advance(TimeSpan.FromDays(8));
        var handler = CreateHandler(order);

        var result = await handler.HandleAsync(Command(order, new NewDishRating(_soupId, true)), CancellationToken.None);

        result.Error.Code.Should().Be("DishRating.RatingClosed");
        _ratings.Ratings.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_APlacedOrder_When_Rating_Then_ReturnsOrderNotPickedUpAndSavesNothing()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(Monday, _soupId), _soupId, _clock);
        var handler = CreateHandler(order);

        var result = await handler.HandleAsync(Command(order, new NewDishRating(_soupId, true)), CancellationToken.None);

        result.Error.Code.Should().Be("DishRating.OrderNotPickedUp");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_ADishNotOnTheOrder_When_Rating_Then_ReturnsDishNotOnOrder()
    {
        var order = PickedUpOrder();
        var handler = CreateHandler(order);

        var result = await handler.HandleAsync(Command(order, new NewDishRating(Guid.CreateVersion7(), true)), CancellationToken.None);

        result.Error.Code.Should().Be("DishRating.DishNotOnOrder");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R16")]
    public async Task Given_AnotherStudentsOrder_When_Rating_Then_ReturnsOrderNotFound()
    {
        var order = PickedUpOrder();
        var handler = CreateHandler(order);
        var command = new RateOrderDishesCommand(order.Id, Guid.CreateVersion7(), [new NewDishRating(_soupId, true)]);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _ratings.Ratings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AnUnknownOrder_When_Rating_Then_ReturnsOrderNotFound()
    {
        var handler = CreateHandler();
        var command = new RateOrderDishesCommand(Guid.CreateVersion7(), Guid.CreateVersion7(), [new NewDishRating(_soupId, true)]);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
    }

    [Fact]
    public async Task Given_AMalformedRequest_When_Rating_Then_ReturnsItsValidationErrorBeforeLookingForTheOrder()
    {
        var handler = CreateHandler();
        var command = new RateOrderDishesCommand(Guid.CreateVersion7(), Guid.CreateVersion7(), []);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("DishRating.EmptyRatings");
    }

    [Fact]
    public async Task Given_ARacingFirstRating_When_TheSaveConflicts_Then_RunsOnceMoreAndSaves()
    {
        var order = PickedUpOrder();
        var handler = CreateHandler(order);
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        _unitOfWork.OnReset = _ratings.Clear;

        var result = await handler.HandleAsync(Command(order, new NewDishRating(_soupId, true)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
        _ratings.Ratings.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_TwoConflictsInARow_When_Rating_Then_ReturnsTheConflictAfterOneRetry()
    {
        var order = PickedUpOrder();
        var handler = CreateHandler(order);
        _unitOfWork.FailNextSaves(ConcurrencyErrors.Conflict, 2);
        _unitOfWork.OnReset = _ratings.Clear;

        var result = await handler.HandleAsync(Command(order, new NewDishRating(_soupId, true)), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.ResetCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ASaveFailingOtherwise_When_Rating_Then_ReturnsItsErrorWithoutARetry()
    {
        var order = PickedUpOrder();
        var handler = CreateHandler(order);
        _unitOfWork.NextSaveError = OrderErrors.NotFound(order.Id);

        var result = await handler.HandleAsync(Command(order, new NewDishRating(_soupId, true)), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.ResetCount.Should().Be(0);
    }

    private Order PickedUpOrder()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(Monday, _soupId), _soupId, _clock);
        order.MarkPickedUp(Monday);
        return order;
    }

    private static RateOrderDishesCommand Command(Order order, params NewDishRating[] ratings) =>
        new(order.Id, order.StudentId, ratings);

    private RateOrderDishesHandler CreateHandler(params Order[] orders) =>
        new(new FakeOrderRepository(orders), _ratings, _unitOfWork, _clock.ToCanteenClock());
}
