using CampusCanteen.Api.Features.Carts.SaveCart;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.Carts.SaveCart;

public sealed class SaveCartHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly Guid StudentId = Guid.CreateVersion7();
    private static readonly Guid Soup = Guid.CreateVersion7();
    private static readonly Guid Pasta = Guid.CreateVersion7();

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly FakeCartRepository _carts = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private DateTime Now => _clock.GetUtcNow().UtcDateTime;

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_NoCartYet_When_Saving_Then_AddsTheCartAndSavesOnce()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 2)], DailyMenuBuilder.Noon), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var cart = _carts.Carts.Should().ContainSingle().Subject;
        cart.StudentId.Should().Be(StudentId);
        cart.MenuDate.Should().Be(Monday);
        cart.PickupStart.Should().Be(DailyMenuBuilder.Noon);
        cart.Lines.Should().Equal(new CartLine(Soup, 2));
        cart.UpdatedAtUtc.Should().Be(Now);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ASavedCart_When_SavingAgain_Then_TheLastSaveWins()
    {
        var saved = Cart.Create(StudentId, Monday, DailyMenuBuilder.Noon, [new(Soup, 2)], Now).Value;
        await _carts.AddAsync(saved);
        _clock.Advance(TimeSpan.FromMinutes(1));
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup, Pasta));

        var result = await handler.HandleAsync(Command([new(Pasta, 1)]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _carts.Carts.Should().Equal(saved);
        saved.Lines.Should().Equal(new CartLine(Pasta, 1));
        saved.PickupStart.Should().BeNull();
        saved.UpdatedAtUtc.Should().Be(Now);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ASavedCart_When_SavingAnEmptyOne_Then_DeletesItWithoutLookingAtTheMenu()
    {
        await _carts.AddAsync(Cart.Create(StudentId, Monday, null, [new(Soup, 2)], Now).Value);
        var handler = CreateHandler(menu: null);

        var result = await handler.HandleAsync(Command([]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _carts.Carts.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_TheCutoffPassed_When_SavingAnEmptyCart_Then_StillDeletesIt()
    {
        await _carts.AddAsync(Cart.Create(StudentId, Monday, null, [new(Soup, 2)], Now).Value);
        var afterCutoff = TestClock.AtLocal(2026, 11, 2, 10, 0);
        var handler = new SaveCartHandler(_carts, new FakeDailyMenuRepository(), _unitOfWork, afterCutoff.ToCanteenClock(), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(Command([]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _carts.Carts.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_OnlyAWindow_When_Saving_Then_KeepsACartWithNoLines()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([], DailyMenuBuilder.Noon), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _carts.Carts.Should().ContainSingle().Which.Lines.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_CartsForPastDaysAndOtherStudents_When_Saving_Then_RemovesOnlyThisStudentsPastCarts()
    {
        var past = Cart.Create(StudentId, Monday.AddDays(-3), null, [new(Soup, 1)], Now).Value;
        var tomorrow = Cart.Create(StudentId, Monday.AddDays(1), null, [new(Soup, 1)], Now).Value;
        var someoneElses = Cart.Create(Guid.CreateVersion7(), Monday.AddDays(-3), null, [new(Soup, 1)], Now).Value;
        await _carts.AddAsync(past);
        await _carts.AddAsync(tomorrow);
        await _carts.AddAsync(someoneElses);
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 1)]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _carts.Carts.Should().NotContain(past).And.Contain([tomorrow, someoneElses]).And.HaveCount(3);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ADishTwice_When_Saving_Then_ReturnsDuplicateLineBeforeLookingAtTheMenu()
    {
        var handler = CreateHandler(menu: null);

        var result = await handler.HandleAsync(Command([new(Soup, 1), new(Soup, 1)]), CancellationToken.None);

        result.Error.Code.Should().Be("Cart.DuplicateLine");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_TheCutoffPassed_When_Saving_Then_ReturnsOrdersClosedAndSavesNothing()
    {
        var afterCutoff = TestClock.AtLocal(2026, 11, 2, 10, 0);
        var handler = new SaveCartHandler(
            _carts, new FakeDailyMenuRepository(DailyMenuBuilder.On(Monday, Soup)), _unitOfWork, afterCutoff.ToCanteenClock(), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(Command([new(Soup, 1)]), CancellationToken.None);

        result.Error.Code.Should().Be("Order.OrdersClosed");
        _carts.Carts.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_NoMenuForTheDay_When_Saving_Then_ReturnsDailyMenuNotFound()
    {
        var handler = CreateHandler(menu: null);

        var result = await handler.HandleAsync(Command([new(Soup, 1)]), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ADishNotOnTheMenu_When_Saving_Then_ReturnsItemNotOnMenu()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 1), new(Pasta, 1)]), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.ItemNotOnMenu");
        result.Error.Message.Should().Contain(Pasta.ToString());
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_AWindowNotOnTheMenu_When_Saving_Then_ReturnsSlotNotFound()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 1)], new TimeOnly(13, 0)), CancellationToken.None);

        result.Error.Code.Should().Be("PickupSlot.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_MorePortionsThanLeft_When_Saving_Then_SavesTheCartAnyway()
    {
        var menu = DailyMenuBuilder.On(Monday, Soup);
        menu.ReservePortions(Soup, 9);
        var handler = CreateHandler(menu);

        var result = await handler.HandleAsync(Command([new(Soup, 2)]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _carts.Carts.Should().ContainSingle().Which.Lines.Should().Equal(new CartLine(Soup, 2));
    }

    [Fact]
    public async Task Given_TheAddFails_When_Saving_Then_ReturnsItsErrorAndSavesNothing()
    {
        _carts.NextAddError = CartErrors.NotFound;
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 1)]), CancellationToken.None);

        result.Error.Code.Should().Be("Cart.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheUpdateFails_When_Saving_Then_ReturnsItsErrorAndSavesNothing()
    {
        await _carts.AddAsync(Cart.Create(StudentId, Monday, null, [new(Soup, 2)], Now).Value);
        _carts.NextUpdateError = CartErrors.NotFound;
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 1)]), CancellationToken.None);

        result.Error.Code.Should().Be("Cart.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheFirstSaveLosesARace_When_Saving_Then_ResetsAndSavesOnTheRetry()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        _unitOfWork.OnReset = _carts.Clear;
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 1)]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
        _carts.Carts.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_BothSavesLoseARace_When_Saving_Then_ReturnsConflictAfterOneRetry()
    {
        _unitOfWork.FailNextSaves(ConcurrencyErrors.Conflict, times: 2);
        _unitOfWork.OnReset = _carts.Clear;
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 1)]), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.ResetCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ASaveFailsForAnotherReason_When_Saving_Then_ReturnsItWithoutARetry()
    {
        _unitOfWork.NextSaveError = CartErrors.NotFound;
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 1)]), CancellationToken.None);

        result.Error.Code.Should().Be("Cart.NotFound");
        _unitOfWork.ResetCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_MoreThanTheShareOfADish_When_Saving_Then_ReturnsTooManyPortionsAndSavesNothing()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, Soup));

        var result = await handler.HandleAsync(Command([new(Soup, 3)]), CancellationToken.None);

        result.Error.Code.Should().Be("Order.TooManyPortions");
        _carts.Carts.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private SaveCartHandler CreateHandler(DailyMenu? menu) =>
        new(
            _carts,
            menu is null ? new FakeDailyMenuRepository() : new FakeDailyMenuRepository(menu),
            _unitOfWork,
            _clock.ToCanteenClock(), TestCanteenOptions.Default);

    private static SaveCartCommand Command(CartLine[] lines, TimeOnly? pickupStart = null) =>
        new(StudentId, Monday, pickupStart, lines);

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_AMenuWithTwoWindows_When_SavingTheSecond_Then_Saves()
    {
        var menu = DailyMenuBuilder.On(Monday, Soup);
        menu.Update([new NewMenuEntry(Soup, 10)], [DailyMenuBuilder.Slot(), new NewPickupSlot(new TimeOnly(12, 30), new TimeOnly(12, 45), 20)]);
        var handler = CreateHandler(menu);

        var result = await handler.HandleAsync(Command([new(Soup, 1)], new TimeOnly(12, 30)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(1);
    }
}
