using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.MenuItems.CreateMenuItem;

public class CreateMenuItemHandlerTests
{
    [Fact]
    public async Task Given_ValidCommand_When_Creating_Then_StoresTheDishSavesOnceAndReturnsIt()
    {
        var menuItems = new FakeMenuItemRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand(" Tomato soup ", "Soup", 12.5m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.Name.Should().Be("Tomato soup");
        result.Value.Price.Should().Be(12.5m);
        result.Value.IsActive.Should().BeTrue();
        menuItems.Items.Should().ContainSingle().Which.Id.Should().Be(result.Value.Id);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_NoDescriptionOrAllergens_When_Creating_Then_ReturnsAnEmptyDescriptionAndNoAllergens()
    {
        var handler = new CreateMenuItemHandler(new FakeMenuItemRepository(), TestAudit.Trail(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Tomato soup", "Soup", 12.5m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.Description.Should().BeEmpty();
        result.Value.Allergens.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R21")]
    [Trait("Rule", "R22")]
    public async Task Given_DescriptionAndAllergens_When_Creating_Then_StoresThemAndReturnsTheNamesInTheListOrder()
    {
        var menuItems = new FakeMenuItemRepository();
        var handler = new CreateMenuItemHandler(menuItems, TestAudit.Trail(), new FakeUnitOfWork());
        var command = new CreateMenuItemCommand("Apple pie", "Dessert", 7m, " Apples in a butter crust ", ["milk", "Gluten", "Eggs"]) { ByAccountId = TestAudit.Actor };

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.Value.Description.Should().Be("Apples in a butter crust");
        result.Value.Allergens.Should().Equal("Gluten", "Eggs", "Milk");
        menuItems.Items.Should().ContainSingle().Which.Allergens.Should().Be(Allergens.Gluten | Allergens.Eggs | Allergens.Milk);
    }

    [Fact]
    [Trait("Rule", "R22")]
    public async Task Given_AnAllergenNotOnTheList_When_Creating_Then_ReturnsUnknownAllergenAndStoresNothing()
    {
        var menuItems = new FakeMenuItemRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Apple pie", "Dessert", 7m, null, ["Milk", "Cinnamon"]) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.UnknownAllergen");
        menuItems.Items.Should().BeEmpty();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R21")]
    public async Task Given_DescriptionTooLong_When_Creating_Then_ReturnsDescriptionTooLongAndStoresNothing()
    {
        var menuItems = new FakeMenuItemRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Apple pie", "Dessert", 7m, new string('a', 301)) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.DescriptionTooLong");
        menuItems.Items.Should().BeEmpty();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_PriceNotAboveZero_When_Creating_Then_ReturnsInvalidPriceAndStoresNothing()
    {
        var menuItems = new FakeMenuItemRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Tomato soup", "Soup", 0m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.InvalidPrice");
        menuItems.Items.Should().BeEmpty();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [Trait("Rule", "R12")]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Given_NoName_When_Creating_Then_ReturnsNameRequired(string? name)
    {
        var menuItems = new FakeMenuItemRepository();
        var handler = new CreateMenuItemHandler(menuItems, TestAudit.Trail(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new CreateMenuItemCommand(name, "Soup", 10m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NameRequired");
        menuItems.Items.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_NameTakenWithOtherCaseAndSpaces_When_Creating_Then_ReturnsDuplicateNameAndStoresNothing()
    {
        var menuItems = new FakeMenuItemRepository(MenuItemBuilder.Active("Tomato soup"));
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("  TOMATO SOUP ", "Soup", 10m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.DuplicateName");
        menuItems.Items.Should().ContainSingle();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_StoreRefusesTheDish_When_Creating_Then_ReturnsTheStoreErrorAndDoesNotSave()
    {
        var menuItems = new FakeMenuItemRepository { NextAddError = ConcurrencyErrors.Conflict };
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Tomato soup", "Soup", 10m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveFails_When_Creating_Then_ReturnsTheSaveError()
    {
        var unitOfWork = new FakeUnitOfWork { NextSaveError = ConcurrencyErrors.Conflict };
        var handler = new CreateMenuItemHandler(new FakeMenuItemRepository(), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Tomato soup", "Soup", 10m) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_NullCommand_When_Creating_Then_Throws()
    {
        var handler = new CreateMenuItemHandler(new FakeMenuItemRepository(), TestAudit.Trail(), new FakeUnitOfWork());

        var create = () => handler.HandleAsync(null!, CancellationToken.None);

        await create.Should().ThrowAsync<ArgumentNullException>();
    }
}
