using CampusCanteen.Api.Features.Orders.UpdateOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.UpdateOrder;

public sealed class UpdateOrderHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly TimeOnly Quarter = DailyMenuBuilder.Noon.AddMinutes(15);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Soup");
    private readonly MenuItem _pasta = MenuItemBuilder.Active("Pasta");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeWalletRepository _wallets = new();
    private readonly FakeSoldOutLog _soldOutLog = new();

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_MorePortions_When_UpdatingOrder_Then_ReservesTheExtraAndSavesOnce()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Value.Lines.Should().Equal(new UpdateOrderLineResponse(_soup.Id, 2, 0m));
        result.Value.Id.Should().Be(order.Id);
        menu.Entries.Single().PortionsLeft.Should().Be(8);
        menu.Slots.Single().Booked.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_FewerPortions_When_UpdatingOrder_Then_ReleasesWhatShrinks()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _clock, new NewOrderLine(_soup.Id, 3));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 1)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Lines.Single().Quantity.Should().Be(1);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R20")]
    [Trait("Rule", "R4")]
    public async Task Given_TheCutoffPassingWhileTheDishesAreRead_When_UpdatingOrder_Then_TheOrderAndTheMenuChangeTogether()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _clock, new NewOrderLine(_soup.Id, 3));
        var dishes = new FakeMenuItemRepository(_soup, _pasta) { WhileReadingByIds = () => _clock.Advance(TimeSpan.FromMinutes(31)) };
        var handler = new UpdateOrderHandler(
            new FakeOrderRepository(order), new FakeDailyMenuRepository(menu), dishes, _wallets, TestWaitlist.Notifier(), _unitOfWork, _soldOutLog, _clock.ToCanteenClock(), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 1)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Lines.Single().Quantity.Should().Be(1);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_ADishSwapped_When_UpdatingOrder_Then_ReleasesTheOldDishAndReservesTheNewOne()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id, _pasta.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_pasta.Id, 2)), CancellationToken.None);

        result.Value.Lines.Should().Equal(new UpdateOrderLineResponse(_pasta.Id, 2, 10m));
        menu.Entries.Single(entry => entry.MenuItemId == _soup.Id).PortionsLeft.Should().Be(10);
        menu.Entries.Single(entry => entry.MenuItemId == _pasta.Id).PortionsLeft.Should().Be(8);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_AnotherWindow_When_UpdatingOrder_Then_MovesTheBooking()
    {
        var menu = MenuWithTwoWindows(laterCapacity: 5);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(MoveCommand(order, Quarter, new NewOrderLine(_soup.Id, 1)), CancellationToken.None);

        result.Value.PickupStart.Should().Be(Quarter);
        order.Pickup.Start.Should().Be(Quarter);
        menu.Slots.Single(slot => slot.Window.Start == DailyMenuBuilder.Noon).Booked.Should().Be(0);
        menu.Slots.Single(slot => slot.Window.Start == Quarter).Booked.Should().Be(1);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_TheSameLinesAndWindow_When_UpdatingOrder_Then_ReturnsTheOrderAndSavesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 1)), CancellationToken.None);

        result.Value.Lines.Should().Equal(new UpdateOrderLineResponse(_soup.Id, 1, 0m));
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_AKeptDishNowInactive_When_UpdatingOrderWithoutMoreOfIt_Then_Succeeds()
    {
        var soup = MenuItemBuilder.Inactive("Soup");
        var menu = DailyMenuBuilder.On(Monday, soup.Id, _pasta.Id);
        var order = OrderBuilder.Placed(menu, soup.Id, _clock);
        var handler = CreateHandler(order, menu, soup, _pasta);

        var result = await handler.HandleAsync(Command(order, (soup.Id, 1), (_pasta.Id, 1)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_NoLinesAndNoOrder_When_UpdatingOrder_Then_ReturnsEmptyLinesBeforeLookingForTheOrder()
    {
        var handler = CreateHandler(new FakeOrderRepository());

        var result = await handler.HandleAsync(
            new UpdateOrderCommand(Guid.CreateVersion7(), Guid.CreateVersion7(), DailyMenuBuilder.Noon, []),
            CancellationToken.None);

        result.Error.Code.Should().Be("Order.EmptyLines");
    }

    [Fact]
    public async Task Given_UnknownOrder_When_UpdatingOrder_Then_ReturnsNotFound()
    {
        var handler = CreateHandler(new FakeOrderRepository());

        var result = await handler.HandleAsync(
            new UpdateOrderCommand(Guid.CreateVersion7(), Guid.CreateVersion7(), DailyMenuBuilder.Noon, [new(_soup.Id, 1)]),
            CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R16")]
    public async Task Given_AnotherStudentsOrder_When_UpdatingOrder_Then_ReturnsNotFoundAndChangesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(
            new UpdateOrderCommand(order.Id, Guid.CreateVersion7(), DailyMenuBuilder.Noon, [new(_soup.Id, 3)]),
            CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        order.Lines.Single().Quantity.Should().Be(1);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_CutoffReached_When_UpdatingOrder_Then_ReturnsOrdersClosedAndChangesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        _clock.Advance(TimeSpan.FromMinutes(30));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 3)), CancellationToken.None);

        result.Error.Code.Should().Be("Order.OrdersClosed");
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_CancelledOrder_When_UpdatingOrder_Then_ReturnsInvalidTransition()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        order.Cancel(_clock.GetUtcNow().UtcDateTime, _clock.ToCanteenClock().CutoffUtc(Monday));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 3)), CancellationToken.None);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_OrderWhoseMenuIsGone_When_UpdatingOrder_Then_ReturnsDailyMenuNotFound()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(Monday, _soup.Id), _soup.Id, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order));

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 3)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
        order.Lines.Single().Quantity.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownDishAdded_When_UpdatingOrder_Then_ReturnsUnknownMenuItem()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 1), new(Guid.CreateVersion7(), 1)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.UnknownMenuItem");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnInactiveDishAdded_When_UpdatingOrder_Then_ReturnsInactive()
    {
        var salad = MenuItemBuilder.Inactive("Salad");
        var menu = DailyMenuBuilder.On(Monday, _soup.Id, salad.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu, _soup, salad);

        var result = await handler.HandleAsync(Command(order, (salad.Id, 1)), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.Inactive");
        order.Lines.Single().MenuItemId.Should().Be(_soup.Id);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_ADishNotOnTheMenuAdded_When_UpdatingOrder_Then_ReturnsItemNotOnMenu()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_pasta.Id, 1)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.ItemNotOnMenu");
        order.Lines.Single().MenuItemId.Should().Be(_soup.Id);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_MoreThanIsLeft_When_UpdatingOrder_Then_ReturnsSoldOutAndRecordsOnlyTheExtraPortions()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        menu.ReservePortions(_soup.Id, 9);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.SoldOut");
        _soldOutLog.Refusals.Should().Equal(new SoldOutRefusal(Monday, _soup.Id, order.StudentId, 1, _clock.GetUtcNow().UtcDateTime));
        order.Lines.Single().Quantity.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_OrderUpdated_When_UpdatingOrder_Then_RecordsNoRefusal()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        await handler.HandleAsync(Command(order, (_soup.Id, 10)), CancellationToken.None);

        _soldOutLog.Refusals.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_AFullWindow_When_UpdatingOrder_Then_ReturnsSlotFullAndKeepsTheOldWindow()
    {
        var menu = MenuWithTwoWindows(laterCapacity: 1);
        menu.BookSlot(Quarter);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(MoveCommand(order, Quarter, new NewOrderLine(_soup.Id, 1)), CancellationToken.None);

        result.Error.Code.Should().Be("PickupSlot.Full");
        order.Pickup.Start.Should().Be(DailyMenuBuilder.Noon);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AWindowNotOnTheMenu_When_UpdatingOrder_Then_ReturnsSlotNotFound()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(MoveCommand(order, Quarter, new NewOrderLine(_soup.Id, 1)), CancellationToken.None);

        result.Error.Code.Should().Be("PickupSlot.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_MenuWithoutTheReservedPortions_When_UpdatingOrderToFewer_Then_ReturnsReleaseExceedsReserved()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id, _pasta.Id);
        var order = OrderBuilder.PlacedWithoutReservation(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_pasta.Id, 1)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.ReleaseExceedsReserved");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_MenuWithoutTheBookedWindow_When_MovingTheWindow_Then_ReturnsSlotNotBooked()
    {
        var menu = MenuWithTwoWindows(laterCapacity: 5);
        var order = OrderBuilder.PlacedWithoutReservation(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(MoveCommand(order, Quarter, new NewOrderLine(_soup.Id, 1)), CancellationToken.None);

        result.Error.Code.Should().Be("PickupSlot.NotBooked");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_RepositoryRefusesTheUpdate_When_UpdatingOrder_Then_ReturnsItsErrorAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var orders = new FakeOrderRepository(order) { NextUpdateError = OrderErrors.NotFound(order.Id) };
        var handler = CreateHandler(orders, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_FirstSaveLosesARace_When_UpdatingOrder_Then_ResetsAndSucceedsOnTheRetry()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        _unitOfWork.OnReset = () => UndoTheFirstAttempt(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
        menu.Entries.Single().PortionsLeft.Should().Be(8);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_BothSavesLoseARace_When_UpdatingOrder_Then_ReturnsConflictAfterOneRetry()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);
        _unitOfWork.FailNextSaves(ConcurrencyErrors.Conflict, times: 2);
        _unitOfWork.OnReset = () => UndoTheFirstAttempt(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    /// <summary>
    /// The fakes hand out live objects, so a lost save leaves the first attempt's change on them. EF Core's reset would
    /// read the stored order and menu again; this puts them back as stored: one soup, nine portions left.
    /// </summary>
    private void UndoTheFirstAttempt(Order order, DailyMenu menu)
    {
        order.Change([new(_soup.Id, 1)], order.Pickup, _clock.GetUtcNow().UtcDateTime, _clock.ToCanteenClock().CutoffUtc(Monday));
        menu.ReleasePortions(_soup.Id, 1);
    }

    private DailyMenu MenuWithTwoWindows(int laterCapacity) =>
        DailyMenu.Publish(
            Monday,
            [new NewMenuEntry(_soup.Id, 10)],
            [DailyMenuBuilder.Slot(), new NewPickupSlot(Quarter, Quarter.AddMinutes(15), laterCapacity)],
            Monday).Value;

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_MoreThanTheShareOfADish_When_UpdatingOrder_Then_ReturnsTooManyPortionsAndChangesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 3)), CancellationToken.None);

        result.Error.Code.Should().Be("Order.TooManyPortions");
        order.Lines.Single().Quantity.Should().Be(1);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_AnOrderAboveTheShareFromBeforeTheRule_When_SentUnchanged_Then_ReturnsItAsItIs()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _clock, new NewOrderLine(_soup.Id, 5));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 5)), CancellationToken.None);

        result.Value.Lines.Should().Equal(new UpdateOrderLineResponse(_soup.Id, 5, 0m));
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_AnOrderAboveTheShareFromBeforeTheRule_When_AnotherDishChanges_Then_ReturnsTooManyPortions()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id, _pasta.Id);
        var order = OrderBuilder.Placed(menu, _clock, new NewOrderLine(_soup.Id, 5));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 5), (_pasta.Id, 1)), CancellationToken.None);

        result.Error.Code.Should().Be("Order.TooManyPortions");
        order.Lines.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_AnOrderAboveTheShareFromBeforeTheRule_When_BroughtWithinIt_Then_ReleasesTheRestAndSaves()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _clock, new NewOrderLine(_soup.Id, 5));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Value.Lines.Should().Equal(new UpdateOrderLineResponse(_soup.Id, 2, 0m));
        menu.Entries.Single().PortionsLeft.Should().Be(8);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_TheManagerRaisedTheDishsPortions_When_UpdatingOrder_Then_TheLargerShareApplies()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        menu.Update([new NewMenuEntry(_soup.Id, 40)], [DailyMenuBuilder.Slot()]);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 8)), CancellationToken.None);

        result.Value.Lines.Should().Equal(new UpdateOrderLineResponse(_soup.Id, 8, 0m));
    }

    private UpdateOrderHandler CreateHandler(Order order, DailyMenu menu) =>
        CreateHandler(new FakeOrderRepository(order), menu);

    private UpdateOrderHandler CreateHandler(Order order, DailyMenu menu, params MenuItem[] dishes) =>
        new(
            new FakeOrderRepository(order),
            new FakeDailyMenuRepository(menu),
            new FakeMenuItemRepository(dishes),
            _wallets,
            TestWaitlist.Notifier(),
            _unitOfWork,
            _soldOutLog,
            _clock.ToCanteenClock(), TestCanteenOptions.Default);

    private UpdateOrderHandler CreateHandler(FakeOrderRepository orders, params DailyMenu[] menus) =>
        new(
            orders,
            new FakeDailyMenuRepository(menus),
            new FakeMenuItemRepository(_soup, _pasta),
            _wallets,
            TestWaitlist.Notifier(),
            _unitOfWork,
            _soldOutLog,
            _clock.ToCanteenClock(), TestCanteenOptions.Default);

    private static UpdateOrderCommand Command(Order order, params (Guid Dish, int Quantity)[] lines) =>
        MoveCommand(order, order.Pickup.Start, [.. lines.Select(line => new NewOrderLine(line.Dish, line.Quantity))]);

    private static UpdateOrderCommand MoveCommand(Order order, TimeOnly pickupStart, params NewOrderLine[] lines) =>
        new(order.Id, order.StudentId, pickupStart, lines);

    [Fact]
    [Trait("Rule", "R3")]
    [Trait("Rule", "R20")]
    public async Task Given_AFullSlotHoldingTheOrder_When_ChangingOnlyTheDishes_Then_KeepsTheBookingAndSucceeds()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        menu.Update([new NewMenuEntry(_soup.Id, 10)], [new NewPickupSlot(DailyMenuBuilder.Noon, Quarter, 1)]);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        menu.Slots.Single().Booked.Should().Be(1);
    }
}
