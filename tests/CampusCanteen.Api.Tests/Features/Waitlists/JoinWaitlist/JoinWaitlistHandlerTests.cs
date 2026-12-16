using CampusCanteen.Api.Features.Waitlists.JoinWaitlist;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Features.Waitlists.JoinWaitlist;

[Trait("Rule", "R41")]
public sealed class JoinWaitlistHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Soup");
    private readonly Guid _student = Guid.CreateVersion7();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Given_ASoldOutDishOnAnOpenDay_When_Joining_Then_AddsTheEntryAndSavesOnce()
    {
        var waitlists = new FakeWaitlistRepository();

        var result = await CreateHandler(waitlists, SoldOutMenu()).HandleAsync(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        waitlists.Entries.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            StudentId = _student,
            MenuDate = Monday,
            MenuItemId = _soup.Id,
            CreatedAtUtc = _clock.GetUtcNow().UtcDateTime,
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AlreadyWaiting_When_JoiningAgain_Then_ChangesNothing()
    {
        var waitlists = new FakeWaitlistRepository(Entry(Monday));

        var result = await CreateHandler(waitlists, SoldOutMenu()).HandleAsync(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        waitlists.Entries.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_EntriesForPastDays_When_Joining_Then_RemovesThem()
    {
        var waitlists = new FakeWaitlistRepository(Entry(Monday.AddDays(-3)));

        await CreateHandler(waitlists, SoldOutMenu()).HandleAsync(Command(), CancellationToken.None);

        waitlists.Entries.Should().ContainSingle().Which.MenuDate.Should().Be(Monday);
    }

    [Fact]
    public async Task Given_ADishWithPortionsLeft_When_Joining_Then_ReturnsNotSoldOut()
    {
        var waitlists = new FakeWaitlistRepository();

        var result = await CreateHandler(waitlists, DailyMenuBuilder.On(Monday, _soup.Id)).HandleAsync(Command(), CancellationToken.None);

        result.Error.Code.Should().Be("Waitlist.NotSoldOut");
        waitlists.Entries.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_TheCutoffPassed_When_Joining_Then_ReturnsOrdersClosed()
    {
        _clock.Advance(TimeSpan.FromHours(1));

        var result = await CreateHandler(new FakeWaitlistRepository(), SoldOutMenu()).HandleAsync(Command(), CancellationToken.None);

        result.Error.Code.Should().Be("Order.OrdersClosed");
    }

    [Fact]
    public async Task Given_NoMenuThatDay_When_Joining_Then_ReturnsNotFound()
    {
        var result = await CreateHandler(new FakeWaitlistRepository()).HandleAsync(Command(), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    public async Task Given_ADishNotOnTheMenu_When_Joining_Then_ReturnsItemNotOnMenu()
    {
        var menu = DailyMenuBuilder.On(Monday, Guid.CreateVersion7());

        var result = await CreateHandler(new FakeWaitlistRepository(), menu).HandleAsync(Command(), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.ItemNotOnMenu");
    }

    [Fact]
    public async Task Given_NoDish_When_Joining_Then_ReturnsMenuItemRequiredBeforeReadingAnything()
    {
        var handler = CreateHandler(new FakeWaitlistRepository());

        var result = await handler.HandleAsync(new JoinWaitlistCommand(_student, Monday, Guid.Empty), CancellationToken.None);

        result.Error.Code.Should().Be("Waitlist.MenuItemRequired");
    }

    [Fact]
    public async Task Given_ALostRace_When_Joining_Then_RetriesOnceAndFindsTheEntry()
    {
        var waitlists = new FakeWaitlistRepository();
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await CreateHandler(waitlists, SoldOutMenu()).HandleAsync(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.ResetCount.Should().Be(1);
        waitlists.Entries.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_ASaveThatFailsOtherwise_When_Joining_Then_ReturnsItWithoutRetrying()
    {
        var failure = Error.Validation("Test.Failure", "fails");
        _unitOfWork.NextSaveError = failure;

        var result = await CreateHandler(new FakeWaitlistRepository(), SoldOutMenu()).HandleAsync(Command(), CancellationToken.None);

        result.Error.Should().Be(failure);
        _unitOfWork.ResetCount.Should().Be(0);
    }

    private DailyMenu SoldOutMenu()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        menu.ReservePortions(_soup.Id, 10);
        return menu;
    }

    private WaitlistEntry Entry(DateOnly day) => WaitlistEntry.Join(_student, day, _soup.Id, _clock.GetUtcNow().UtcDateTime).Value;

    private JoinWaitlistCommand Command() => new(_student, Monday, _soup.Id);

    private JoinWaitlistHandler CreateHandler(FakeWaitlistRepository waitlists, params DailyMenu[] menus) =>
        new(waitlists, new FakeDailyMenuRepository(menus), _unitOfWork, _clock.ToCanteenClock());
}
