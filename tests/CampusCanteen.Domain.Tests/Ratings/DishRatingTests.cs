using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Ratings;

namespace CampusCanteen.Domain.Tests.Ratings;

public class DishRatingTests
{
    private static readonly Guid Student = Guid.Parse("01a10000-0000-7000-8000-0000000000aa");
    private static readonly Guid Soup = Guid.Parse("01a10000-0000-7000-8000-000000000001");
    private static readonly Guid Pasta = Guid.Parse("01a10000-0000-7000-8000-000000000002");
    private static readonly Guid Cake = Guid.Parse("01a10000-0000-7000-8000-000000000003");
    private static readonly DateOnly MenuDate = new(2026, 11, 2);
    private static readonly PickupWindow Noon = PickupWindow.Create(new TimeOnly(12, 0), new TimeOnly(12, 15)).Value;
    private static readonly DateTime PlacedAt = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime RatedAt = new(2026, 11, 3, 11, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ChangedAt = new(2026, 11, 4, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    [Trait("Rule", "R31")]
    public void Given_PickedUpOrder_When_Rating_Then_ReturnsANewRatingPerDish()
    {
        var order = PickedUpOrder();

        var result = DishRating.Rate(order, [], [new(Soup, true), new(Pasta, false)], MenuDate.AddDays(1), RatedAt);

        result.Value.Should().HaveCount(2);
        result.Value[0].Should().BeEquivalentTo(new
        {
            OrderId = order.Id,
            StudentId = Student,
            MenuItemId = Soup,
            Liked = true,
            RatedAtUtc = RatedAt,
        });
        result.Value[0].Id.Version.Should().Be(7);
        result.Value[1].Liked.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R31")]
    public void Given_ADishRatedBefore_When_RatingItAgain_Then_ChangesThatRatingAndAddsNone()
    {
        var order = PickedUpOrder();
        var first = DishRating.Rate(order, [], [new(Soup, true)], MenuDate, RatedAt).Value;

        var result = DishRating.Rate(order, first, [new(Soup, false), new(Pasta, true)], MenuDate.AddDays(2), ChangedAt);

        first[0].Liked.Should().BeFalse();
        first[0].RatedAtUtc.Should().Be(ChangedAt);
        result.Value.Should().ContainSingle().Which.MenuItemId.Should().Be(Pasta);
    }

    [Theory]
    [Trait("Rule", "R31")]
    [InlineData(0)]
    [InlineData(7)]
    public void Given_ADayWithinTheSevenDays_When_Rating_Then_Succeeds(int daysAfter)
    {
        var order = PickedUpOrder();

        var result = DishRating.Rate(order, [], [new(Soup, true)], MenuDate.AddDays(daysAfter), RatedAt);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R31")]
    public void Given_TheEighthDayAfter_When_Rating_Then_ReturnsRatingClosed()
    {
        var order = PickedUpOrder();

        var result = DishRating.Rate(order, [], [new(Soup, true)], MenuDate.AddDays(8), RatedAt);

        result.Error.Code.Should().Be("DishRating.RatingClosed");
    }

    [Fact]
    [Trait("Rule", "R31")]
    public void Given_ARatingOnTheEighthDay_When_ChangingIt_Then_ReturnsRatingClosedAndKeepsIt()
    {
        var order = PickedUpOrder();
        var first = DishRating.Rate(order, [], [new(Soup, true)], MenuDate, RatedAt).Value;

        var result = DishRating.Rate(order, first, [new(Soup, false)], MenuDate.AddDays(8), ChangedAt);

        result.Error.Code.Should().Be("DishRating.RatingClosed");
        first[0].Liked.Should().BeTrue();
        first[0].RatedAtUtc.Should().Be(RatedAt);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public void Given_APlacedOrder_When_Rating_Then_ReturnsOrderNotPickedUp()
    {
        var order = PlacedOrder();

        var result = DishRating.Rate(order, [], [new(Soup, true)], MenuDate, RatedAt);

        result.Error.Code.Should().Be("DishRating.OrderNotPickedUp");
    }

    [Fact]
    [Trait("Rule", "R31")]
    public void Given_ANoShowOrder_When_Rating_Then_ReturnsOrderNotPickedUp()
    {
        var order = PlacedOrder();
        order.MarkNoShow(new DateTime(2026, 11, 2, 10, 30, 0, DateTimeKind.Utc), new DateTime(2026, 11, 2, 10, 15, 0, DateTimeKind.Utc));

        var result = DishRating.Rate(order, [], [new(Soup, true)], MenuDate, RatedAt);

        result.Error.Code.Should().Be("DishRating.OrderNotPickedUp");
    }

    [Fact]
    [Trait("Rule", "R31")]
    public void Given_ACancelledOrder_When_Rating_Then_ReturnsOrderNotPickedUp()
    {
        var order = PlacedOrder();
        order.Cancel(PlacedAt, new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc));

        var result = DishRating.Rate(order, [], [new(Soup, true)], MenuDate, RatedAt);

        result.Error.Code.Should().Be("DishRating.OrderNotPickedUp");
    }

    [Fact]
    [Trait("Rule", "R31")]
    public void Given_ADishNotOnTheOrder_When_Rating_Then_ReturnsDishNotOnOrderAndChangesNothing()
    {
        var order = PickedUpOrder();
        var first = DishRating.Rate(order, [], [new(Soup, true)], MenuDate, RatedAt).Value;

        var result = DishRating.Rate(order, first, [new(Soup, false), new(Cake, true)], MenuDate, ChangedAt);

        result.Error.Code.Should().Be("DishRating.DishNotOnOrder");
        result.Error.Message.Should().Contain(Cake.ToString());
        first[0].Liked.Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(MalformedRatings))]
    public void Given_AMalformedRequest_When_CheckingIt_Then_ReturnsItsValidationError(NewDishRating[] ratings, string expectedCode)
    {
        var result = DishRating.CanRate(ratings);

        result.Error.Code.Should().Be(expectedCode);
    }

    public static TheoryData<NewDishRating[], string> MalformedRatings() => new()
    {
        { [], "DishRating.EmptyRatings" },
        { [new(Guid.Empty, true)], "DishRating.MenuItemRequired" },
        { [new(Soup, true), new(Guid.Empty, true)], "DishRating.MenuItemRequired" },
        { [new(Soup, true), null!], "DishRating.MenuItemRequired" },
        { [null!], "DishRating.MenuItemRequired" },
        { [new(Soup, null)], "DishRating.LikedRequired" },
        { [new(Soup, true), new(Pasta, null)], "DishRating.LikedRequired" },
        { [new(Soup, true), new(Soup, false)], "DishRating.DuplicateDish" },
    };

    [Fact]
    public void Given_AMalformedRequest_When_Rating_Then_ReturnsItsValidationErrorBeforeTheOrder()
    {
        var order = PlacedOrder();

        var result = DishRating.Rate(order, [], [], MenuDate, RatedAt);

        result.Error.Code.Should().Be("DishRating.EmptyRatings");
    }

    [Fact]
    public void Given_ALocalInstant_When_Rating_Then_Throws()
    {
        var order = PickedUpOrder();
        var local = new DateTime(2026, 11, 3, 13, 0, 0, DateTimeKind.Local);

        var act = () => DishRating.Rate(order, [], [new(Soup, true)], MenuDate, local);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_ARatingOfAnotherOrder_When_Rating_Then_Throws()
    {
        var other = PickedUpOrder();
        var theirs = DishRating.Rate(other, [], [new(Soup, true)], MenuDate, RatedAt).Value;

        var act = () => DishRating.Rate(PickedUpOrder(), theirs, [new(Soup, true)], MenuDate, RatedAt);

        act.Should().Throw<ArgumentException>().WithParameterName("existing");
    }

    [Theory]
    [Trait("Rule", "R31")]
    [InlineData(OrderStatus.PickedUp, 7, true)]
    [InlineData(OrderStatus.PickedUp, 8, false)]
    [InlineData(OrderStatus.NoShow, 1, false)]
    public void Given_AStatusAndADay_When_AskingIsOpen_Then_OnlyAPickedUpOrderWithinTheDaysIs(OrderStatus status, int daysAfter, bool expected)
    {
        var open = DishRating.IsOpen(status, MenuDate, MenuDate.AddDays(daysAfter));

        open.Should().Be(expected);
    }

    private static Order PlacedOrder() => Order.Place(Student, MenuDate, Noon, PlacedAt, [new(Soup, 1), new(Pasta, 2)]).Value;

    private static Order PickedUpOrder()
    {
        var order = PlacedOrder();
        order.MarkPickedUp(MenuDate);
        return order;
    }
}
