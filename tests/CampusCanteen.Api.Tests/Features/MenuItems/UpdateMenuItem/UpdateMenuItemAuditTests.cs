using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.MenuItems.UpdateMenuItem;

[Trait("Rule", "R45")]
public sealed class UpdateMenuItemAuditTests
{
    private readonly MenuItem _soup = MenuItemBuilder.Active("Tomato soup");
    private readonly FakeAuditLogRepository _audit = new();

    private UpdateMenuItemHandler Handler => new(new FakeMenuItemRepository(_soup), TestAudit.Trail(_audit), new FakeUnitOfWork());

    [Fact]
    public async Task Given_ANewPrice_When_Updating_Then_RecordsAChangeWithTheOldAndNewPrice()
    {
        await Handler.HandleAsync(Command(price: 12m), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.DishChanged);
        entry.ActorId.Should().Be(TestAudit.Actor);
        entry.TargetId.Should().Be(_soup.Id);
        entry.TargetLabel.Should().Be("Tomato soup");
        entry.Amount.Should().Be(12m);
        entry.PreviousAmount.Should().Be(10m);
    }

    [Fact]
    public async Task Given_ANewNameAtTheSamePrice_When_Updating_Then_RecordsAChangeUnderTheNewNameWithNoPrice()
    {
        await Handler.HandleAsync(Command(name: "Lentil soup"), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.DishChanged);
        entry.TargetLabel.Should().Be("Lentil soup");
        entry.Amount.Should().BeNull();
        entry.PreviousAmount.Should().BeNull();
    }

    [Theory]
    [InlineData("Main", null, null)]
    [InlineData("Soup", "Made with fresh tomatoes", null)]
    [InlineData("Soup", null, "Celery")]
    public async Task Given_OneDetailChanged_When_Updating_Then_RecordsAChange(string category, string? description, string? allergen)
    {
        var command = Command(category: category) with { Description = description, Allergens = allergen is null ? null : [allergen] };

        await Handler.HandleAsync(command, CancellationToken.None);

        _audit.Entries.Should().ContainSingle().Which.Action.Should().Be(AuditAction.DishChanged);
    }

    [Fact]
    public async Task Given_NothingChanged_When_Updating_Then_RecordsNothing()
    {
        await Handler.HandleAsync(Command(), CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_OnlyDeactivated_When_Updating_Then_RecordsADeactivationAlone()
    {
        await Handler.HandleAsync(Command(isActive: false), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.DishDeactivated);
        entry.TargetLabel.Should().Be("Tomato soup");
    }

    [Fact]
    public async Task Given_AnInactiveDishReactivated_When_Updating_Then_RecordsAReactivation()
    {
        _soup.SetActive(false);

        await Handler.HandleAsync(Command(isActive: true), CancellationToken.None);

        _audit.Entries.Should().ContainSingle().Which.Action.Should().Be(AuditAction.DishReactivated);
    }

    [Fact]
    public async Task Given_ANewPriceAndDeactivated_When_Updating_Then_RecordsTheChangeThenTheDeactivation()
    {
        await Handler.HandleAsync(Command(price: 11m, isActive: false), CancellationToken.None);

        _audit.Entries.Select(entry => entry.Action).Should().Equal(AuditAction.DishChanged, AuditAction.DishDeactivated);
    }

    [Fact]
    public async Task Given_AnUnknownDish_When_Updating_Then_RecordsNothing()
    {
        var command = Command(price: 12m) with { Id = Guid.CreateVersion7() };

        await Handler.HandleAsync(command, CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    private UpdateMenuItemCommand Command(string name = "Tomato soup", string category = "Soup", decimal price = 10m, bool? isActive = null) =>
        new(_soup.Id, name, category, price, isActive) { ByAccountId = TestAudit.Actor };
}
