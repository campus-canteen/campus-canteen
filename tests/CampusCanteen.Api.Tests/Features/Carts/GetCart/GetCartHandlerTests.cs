using CampusCanteen.Api.Features.Carts.GetCart;
using CampusCanteen.Domain.Carts;

namespace CampusCanteen.Api.Tests.Features.Carts.GetCart;

public sealed class GetCartHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly Guid StudentId = Guid.CreateVersion7();
    private static readonly Guid Soup = Guid.CreateVersion7();

    private readonly TestClock _clock = TestClock.MondayMorning();

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ASavedCart_When_GettingIt_Then_ReturnsItsWindowAndLines()
    {
        var cart = Cart.Create(StudentId, Monday, DailyMenuBuilder.Noon, [new(Soup, 2)], _clock.GetUtcNow().UtcDateTime).Value;
        var handler = new GetCartHandler(new FakeCartRepository(cart), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetCartQuery(StudentId, Monday), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new GetCartResponse(Monday, DailyMenuBuilder.Noon, [new GetCartLineResponse(Soup, 2)]));
    }

    [Fact]
    public async Task Given_NoCart_When_GettingIt_Then_ReturnsAnEmptyCart()
    {
        var handler = new GetCartHandler(new FakeCartRepository(), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetCartQuery(StudentId, Monday), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(GetCartResponse.Empty(Monday));
    }

    [Fact]
    public async Task Given_AnotherStudentsCart_When_GettingIt_Then_ReturnsAnEmptyCart()
    {
        var theirs = Cart.Create(Guid.CreateVersion7(), Monday, null, [new(Soup, 1)], _clock.GetUtcNow().UtcDateTime).Value;
        var handler = new GetCartHandler(new FakeCartRepository(theirs), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetCartQuery(StudentId, Monday), CancellationToken.None);

        result.Value.Lines.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_TheDaysOrdersHaveClosed_When_GettingTheCart_Then_ReturnsAnEmptyCart()
    {
        var cart = Cart.Create(StudentId, Monday, DailyMenuBuilder.Noon, [new(Soup, 2)], _clock.GetUtcNow().UtcDateTime).Value;
        var afterCutoff = TestClock.AtLocal(2026, 11, 2, 10, 0);
        var handler = new GetCartHandler(new FakeCartRepository(cart), afterCutoff.ToCanteenClock());

        var result = await handler.HandleAsync(new GetCartQuery(StudentId, Monday), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(GetCartResponse.Empty(Monday));
    }

    [Fact]
    public async Task Given_NoDate_When_GettingTheCart_Then_ReturnsMenuDateRequired()
    {
        var handler = new GetCartHandler(new FakeCartRepository(), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetCartQuery(StudentId, default), CancellationToken.None);

        result.Error.Code.Should().Be("Cart.MenuDateRequired");
    }
}
