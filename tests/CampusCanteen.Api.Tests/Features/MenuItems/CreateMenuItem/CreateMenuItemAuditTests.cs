using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Features.MenuItems.CreateMenuItem;

[Trait("Rule", "R45")]
public sealed class CreateMenuItemAuditTests
{
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Given_ANewDish_When_Creating_Then_RecordsWhoMadeItWithItsNameAndPrice()
    {
        var handler = new CreateMenuItemHandler(new FakeMenuItemRepository(), TestAudit.Trail(_audit), _unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand(" Tomato soup ", "Soup", 12.5m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.ActorId.Should().Be(TestAudit.Actor);
        entry.Action.Should().Be(AuditAction.DishCreated);
        entry.TargetId.Should().Be(result.Value.Id);
        entry.TargetLabel.Should().Be("Tomato soup");
        entry.Amount.Should().Be(12.5m);
        entry.AtUtc.Should().Be(TestClock.MondayMorning().GetUtcNow().UtcDateTime);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ANameTaken_When_Creating_Then_RecordsNothing()
    {
        var handler = new CreateMenuItemHandler(new FakeMenuItemRepository(MenuItemBuilder.Active("Tomato soup")), TestAudit.Trail(_audit), _unitOfWork);

        await handler.HandleAsync(new CreateMenuItemCommand("tomato soup", "Soup", 12.5m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }
}
