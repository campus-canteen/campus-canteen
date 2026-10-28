using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

namespace CampusCanteen.Api.Tests.Features.MenuItems.CreateMenuItem;

public class CreateMenuItemHandlerTests
{
    [Fact]
    public async Task Given_ValidCommand_When_Creating_Then_StoresTheDishSavesOnceAndReturnsIt()
    {
        var menuItems = new FakeMenuItemRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand(" Tomato soup ", "Soup", 12.5m), CancellationToken.None);

        result.Value.Name.Should().Be("Tomato soup");
        result.Value.Price.Should().Be(12.5m);
        result.Value.IsActive.Should().BeTrue();
        menuItems.Items.Should().ContainSingle().Which.Id.Should().Be(result.Value.Id);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_PriceNotAboveZero_When_Creating_Then_ReturnsInvalidPriceAndStoresNothing()
    {
        var menuItems = new FakeMenuItemRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Tomato soup", "Soup", 0m), CancellationToken.None);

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
        var handler = new CreateMenuItemHandler(menuItems, new FakeUnitOfWork());

        var result = await handler.HandleAsync(new CreateMenuItemCommand(name, "Soup", 10m), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NameRequired");
        menuItems.Items.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_NameTakenWithOtherCaseAndSpaces_When_Creating_Then_ReturnsDuplicateNameAndStoresNothing()
    {
        var menuItems = new FakeMenuItemRepository(MenuItemBuilder.Active("Tomato soup"));
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("  TOMATO SOUP ", "Soup", 10m), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.DuplicateName");
        menuItems.Items.Should().ContainSingle();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_StoreRefusesTheDish_When_Creating_Then_ReturnsTheStoreErrorAndDoesNotSave()
    {
        var menuItems = new FakeMenuItemRepository { NextAddError = ConcurrencyErrors.Conflict };
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateMenuItemHandler(menuItems, unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Tomato soup", "Soup", 10m), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveFails_When_Creating_Then_ReturnsTheSaveError()
    {
        var unitOfWork = new FakeUnitOfWork { NextSaveError = ConcurrencyErrors.Conflict };
        var handler = new CreateMenuItemHandler(new FakeMenuItemRepository(), unitOfWork);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Tomato soup", "Soup", 10m), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_NullCommand_When_Creating_Then_Throws()
    {
        var handler = new CreateMenuItemHandler(new FakeMenuItemRepository(), new FakeUnitOfWork());

        var create = () => handler.HandleAsync(null!, CancellationToken.None);

        await create.Should().ThrowAsync<ArgumentNullException>();
    }
}
