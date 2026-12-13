using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.PlaceOrder;

public sealed class PlaceOrderHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Soup");
    private readonly FakeOrderRepository _orders = new();
    private readonly FakeCartRepository _carts = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeWalletRepository _wallets = new();
    private readonly FakeSoldOutLog _soldOutLog = new();
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly FakeAccountRepository _accounts;
    private readonly FakeEmailSender _email = new();

    public PlaceOrderHandlerTests() => _accounts = new FakeAccountRepository(_student);

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_PublishedMenu_When_PlacingOrder_Then_ReservesStockBooksTheSlotAndSavesOnce()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var studentId = Guid.CreateVersion7();
        var handler = CreateHandler(menu, _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, studentId: studentId), CancellationToken.None);

        result.Value.StudentId.Should().Be(studentId);
        result.Value.PickupStart.Should().Be(DailyMenuBuilder.Noon);
        result.Value.Lines.Should().Equal(new PlaceOrderLineResponse(_soup.Id, 1, 10m));
        _orders.Orders.Should().ContainSingle(order => order.Id == result.Value.Id);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        menu.Slots.Single().Booked.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_NoLinesAndNoMenu_When_PlacingOrder_Then_ReturnsEmptyLinesBeforeLookingForTheMenu()
    {
        var handler = new PlaceOrderHandler(
            _orders,
            new FakeDailyMenuRepository(),
            new FakeMenuItemRepository(),
            _carts,
            _accounts,
            _email,
            _wallets,
            _unitOfWork,
            _soldOutLog,
            _clock.ToCanteenClock(), TestCanteenOptions.Default);
        var command = new PlaceOrderCommand(Guid.CreateVersion7(), Monday, DailyMenuBuilder.Noon, []);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("Order.EmptyLines");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_CutoffPassed_When_PlacingOrder_Then_ReturnsOrdersClosedAndDoesNotSave()
    {
        var clock = TestClock.AtLocal(2026, 11, 2, 10, 0);
        var handler = new PlaceOrderHandler(
            _orders,
            new FakeDailyMenuRepository(DailyMenuBuilder.On(Monday, _soup.Id)),
            new FakeMenuItemRepository(_soup),
            _carts,
            _accounts,
            _email,
            _wallets,
            _unitOfWork,
            _soldOutLog,
            clock.ToCanteenClock(), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.OrdersClosed");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_NoMenuForTheDate_When_PlacingOrder_Then_ReturnsDailyMenuNotFoundAndDoesNotSave()
    {
        var handler = new PlaceOrderHandler(
            _orders,
            new FakeDailyMenuRepository(),
            new FakeMenuItemRepository(_soup),
            _carts,
            _accounts,
            _email,
            _wallets,
            _unitOfWork,
            _soldOutLog,
            _clock.ToCanteenClock(), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_ActiveOrder_When_PlacingOrder_Then_ReturnsAlreadyExistsAndDoesNotSave()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);
        _orders.HasActiveOrder = true;

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.AlreadyExists");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_UnknownDish_When_PlacingOrder_Then_ReturnsUnknownMenuItemAndDoesNotSave()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        var result = await handler.HandleAsync(Command(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.UnknownMenuItem");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_InactiveDish_When_PlacingOrder_Then_ReturnsInactiveAndDoesNotSave()
    {
        var retired = MenuItemBuilder.Inactive("Old soup");
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, retired.Id), retired);

        var result = await handler.HandleAsync(Command(retired.Id), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.Inactive");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_DishNotOnTheMenu_When_PlacingOrder_Then_ReturnsItemNotOnMenuAndDoesNotSave()
    {
        var pasta = MenuItemBuilder.Active("Pasta");
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup, pasta);

        var result = await handler.HandleAsync(Command(pasta.Id), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.ItemNotOnMenu");
        _unitOfWork.SaveCount.Should().Be(0);
        _soldOutLog.Refusals.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_MorePortionsThanLeft_When_PlacingOrder_Then_ReturnsSoldOutAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        menu.ReservePortions(_soup.Id, 9);
        var handler = CreateHandler(menu, _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, quantity: 2), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.SoldOut");
        _orders.Orders.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_SoldOutDish_When_PlacingOrder_Then_RecordsTheRefusalWithThePortionsAskedFor()
    {
        var pasta = MenuItemBuilder.Active("Pasta");
        var studentId = Guid.CreateVersion7();
        var menu = DailyMenuBuilder.On(Monday, _soup.Id, pasta.Id);
        menu.ReservePortions(pasta.Id, 9);
        var handler = CreateHandler(menu, _soup, pasta);
        var command = new PlaceOrderCommand(studentId, Monday, DailyMenuBuilder.Noon, [new(_soup.Id, 1), new(pasta.Id, 2)]);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.SoldOut");
        _soldOutLog.Refusals.Should().Equal(new SoldOutRefusal(Monday, pasta.Id, studentId, 2, _clock.GetUtcNow().UtcDateTime));
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_OrderPlaced_When_PlacingOrder_Then_RecordsNoRefusal()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _soldOutLog.Refusals.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_SlotNotOnTheMenu_When_PlacingOrder_Then_ReturnsSlotNotFoundAndDoesNotSave()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, pickupStart: new TimeOnly(13, 0)), CancellationToken.None);

        result.Error.Code.Should().Be("PickupSlot.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_FullSlot_When_PlacingOrder_Then_ReturnsSlotFullAndDoesNotSave()
    {
        var menu = DailyMenu.Publish(
            Monday,
            [new NewMenuEntry(_soup.Id, 10)],
            [new NewPickupSlot(DailyMenuBuilder.Noon, DailyMenuBuilder.Noon.AddMinutes(15), 1)],
            Monday).Value;
        menu.BookSlot(DailyMenuBuilder.Noon);
        var handler = CreateHandler(menu, _soup);

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("PickupSlot.Full");
        _orders.Orders.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
        _soldOutLog.Refusals.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_RepositoryRefusesTheOrder_When_PlacingOrder_Then_ReturnsItsErrorAndDoesNotSave()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);
        _orders.NextAddError = OrderErrors.DuplicateId(Guid.CreateVersion7());

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.DuplicateId");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_FirstSaveLosesARace_When_PlacingOrder_Then_ResetsAndSucceedsOnTheRetry()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        _unitOfWork.OnReset = _orders.Clear;

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
        _orders.Orders.Should().ContainSingle();
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_BothSavesLoseARace_When_PlacingOrder_Then_ReturnsConflictAfterOneRetry()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);
        _unitOfWork.FailNextSaves(ConcurrencyErrors.Conflict, times: 2);
        _unitOfWork.OnReset = _orders.Clear;

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ACartForTheDayAndAnother_When_PlacingOrder_Then_RemovesOnlyThatDaysCart()
    {
        var studentId = Guid.CreateVersion7();
        var tuesdayCart = CartOf(studentId, Monday.AddDays(1));
        await _carts.AddAsync(CartOf(studentId, Monday));
        await _carts.AddAsync(tuesdayCart);
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, studentId: studentId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _carts.Carts.Should().Equal(tuesdayCart);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ACartForTheDay_When_TheOrderIsRefused_Then_KeepsTheCart()
    {
        var studentId = Guid.CreateVersion7();
        await _carts.AddAsync(CartOf(studentId, Monday));
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, quantity: 3, studentId: studentId), CancellationToken.None);

        result.Error.Code.Should().Be("Order.TooManyPortions");
        _carts.Carts.Should().ContainSingle();
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_ExactlyTheShareOfADish_When_PlacingOrder_Then_PlacesIt()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var handler = CreateHandler(menu, _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, quantity: 2), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        menu.Entries.Single().PortionsLeft.Should().Be(8);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_MoreThanTheShareOfADish_When_PlacingOrder_Then_ReturnsTooManyPortionsAndReservesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var handler = CreateHandler(menu, _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, quantity: 3), CancellationToken.None);

        result.Error.Code.Should().Be("Order.TooManyPortions");
        menu.Entries.Single().PortionsLeft.Should().Be(10);
        menu.Slots.Single().Booked.Should().Be(0);
        _soldOutLog.Refusals.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [Trait("Rule", "R29")]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public async Task Given_ADishWithFewPortions_When_PlacingOrder_Then_AllowsOnePortion(int quantity, bool placed)
    {
        var menu = DailyMenu.Publish(Monday, [new NewMenuEntry(_soup.Id, 4)], [DailyMenuBuilder.Slot()], Monday).Value;
        var handler = CreateHandler(menu, _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, quantity), CancellationToken.None);

        result.IsSuccess.Should().Be(placed);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_ALargerShareInTheSettings_When_PlacingOrder_Then_UsesIt()
    {
        var handler = new PlaceOrderHandler(
            _orders,
            new FakeDailyMenuRepository(DailyMenuBuilder.On(Monday, _soup.Id)),
            new FakeMenuItemRepository(_soup),
            _carts,
            _accounts,
            _email,
            _wallets,
            _unitOfWork,
            _soldOutLog,
            _clock.ToCanteenClock(),
            TestCanteenOptions.WithShare(50));

        var result = await handler.HandleAsync(Command(_soup.Id, quantity: 5), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_TheStudentsAccount_When_PlacingOrder_Then_EmailsThemOneConfirmationOfTheSavedOrder()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, quantity: 2, studentId: _student.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(1);
        var mail = _email.Sent.Should().ContainSingle().Subject;
        mail.To.Should().Be("ana@info.uaic.ro");
        mail.Subject.Should().Be("Your CampusCanteen order for Monday 2 November 2026");
        mail.Body.Should().Contain("Pickup: 12:00–12:15").And.Contain("2 × Soup: 20.00 RON").And.Contain("until 10:00");
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_ThePagesLanguage_When_PlacingOrder_Then_TheConfirmationIsInIt()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        await handler.HandleAsync(Command(_soup.Id, studentId: _student.Id, language: "ro"), CancellationToken.None);

        _email.Sent.Should().ContainSingle().Which.Subject.Should().Be("Comanda ta CampusCanteen pentru luni, 2 noiembrie 2026");
    }

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_AStoredLanguage_When_PlacingOrderFromAPageInAnother_Then_TheConfirmationIsInTheStoredOne()
    {
        _student.ChangeProfile(new ProfileChange(null, "fr", null));
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        await handler.HandleAsync(Command(_soup.Id, studentId: _student.Id, language: "ro"), CancellationToken.None);

        _email.Sent.Should().ContainSingle().Which.Subject.Should().StartWith("Votre commande CampusCanteen");
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_TheSendFails_When_PlacingOrder_Then_TheOrderIsStillPlacedAndSaved()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);
        _email.NextError = EmailErrors.SendFailed;

        var result = await handler.HandleAsync(Command(_soup.Id, studentId: _student.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _orders.Orders.Should().ContainSingle(order => order.Id == result.Value.Id);
        _unitOfWork.SaveCount.Should().Be(1);
        _email.Sent.Should().BeEmpty();
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_TheRequestIsCancelledOnceTheOrderIsSaved_When_PlacingOrder_Then_TheConfirmationIsStillSent()
    {
        // The fakes before the email ignore the token, as a save that finished before the student left the page.
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);
        using var left = new CancellationTokenSource();
        await left.CancelAsync();

        var result = await handler.HandleAsync(Command(_soup.Id, studentId: _student.Id), left.Token);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(1);
        _email.Sent.Should().ContainSingle().Which.To.Should().Be("ana@info.uaic.ro");
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_ARefusedOrder_When_PlacingOrder_Then_SendsNothing()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        var result = await handler.HandleAsync(Command(_soup.Id, quantity: 3, studentId: _student.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        _email.Sent.Should().BeEmpty();
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_BothSavesLoseARace_When_PlacingOrder_Then_SendsNothing()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);
        _unitOfWork.FailNextSaves(ConcurrencyErrors.Conflict, times: 2);
        _unitOfWork.OnReset = _orders.Clear;

        await handler.HandleAsync(Command(_soup.Id, studentId: _student.Id), CancellationToken.None);

        _email.Sent.Should().BeEmpty();
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_TheFirstSaveLosesARace_When_PlacingOrder_Then_EmailsOnceAfterTheRetry()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        _unitOfWork.OnReset = _orders.Clear;

        await handler.HandleAsync(Command(_soup.Id, studentId: _student.Id), CancellationToken.None);

        _email.Sent.Should().ContainSingle();
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_NoAccountForTheStudent_When_PlacingOrder_Then_PlacesTheOrderAndSendsNothing()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id), _soup);

        var result = await handler.HandleAsync(Command(_soup.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _email.Sent.Should().BeEmpty();
    }

    private PlaceOrderHandler CreateHandler(DailyMenu menu, params MenuItem[] dishes) =>
        new(
            _orders,
            new FakeDailyMenuRepository(menu),
            new FakeMenuItemRepository(dishes),
            _carts,
            _accounts,
            _email,
            _wallets,
            _unitOfWork,
            _soldOutLog,
            _clock.ToCanteenClock(), TestCanteenOptions.Default);

    private static PlaceOrderCommand Command(
        Guid dishId,
        int quantity = 1,
        TimeOnly? pickupStart = null,
        Guid? studentId = null,
        string? language = null) =>
        new(studentId ?? Guid.CreateVersion7(), Monday, pickupStart ?? DailyMenuBuilder.Noon, [new(dishId, quantity)], language);

    private Cart CartOf(Guid studentId, DateOnly date) =>
        Cart.Create(studentId, date, null, [new CartLine(_soup.Id, 1)], _clock.GetUtcNow().UtcDateTime).Value;
}
