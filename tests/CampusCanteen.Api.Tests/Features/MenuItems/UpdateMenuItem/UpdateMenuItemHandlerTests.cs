using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

namespace CampusCanteen.Api.Tests.Features.MenuItems.UpdateMenuItem;

public class UpdateMenuItemHandlerTests
{
    [Fact]
    public async Task Given_ExistingDish_When_Updating_Then_ChangesItSavesOnceAndReturnsIt()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Lentil soup", "Starter", 13m, null), CancellationToken.None);

        result.Value.Name.Should().Be("Lentil soup");
        soup.Category.Should().Be("Starter");
        soup.Price.Amount.Should().Be(13m);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownId_When_Updating_Then_ReturnsNotFound()
    {
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(Guid.CreateVersion7(), "Soup", "Soup", 10m, null), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NotFound");
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_PriceNotAboveZero_When_Updating_Then_ReturnsInvalidPriceAndKeepsTheDish()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Tomato soup", "Soup", -1m, null), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.InvalidPrice");
        soup.Price.Amount.Should().Be(10m);
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_NameOfAnotherDish_When_Renaming_Then_ReturnsDuplicateNameAndChangesNothing()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var pasta = MenuItemBuilder.Active("Pasta");
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup, pasta), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(pasta.Id, "tomato SOUP", "Soup", 99m, false), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.DuplicateName");
        pasta.Name.Should().Be("Pasta");
        pasta.Price.Amount.Should().Be(10m);
        pasta.IsActive.Should().BeTrue();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_ItsOwnNameInOtherCase_When_Renaming_Then_Succeeds()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "TOMATO soup", "Soup", 10m, null), CancellationToken.None);

        result.Value.Name.Should().Be("TOMATO soup");
    }

    [Theory]
    [Trait("Rule", "R12")]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Given_NoName_When_Updating_Then_ReturnsNameRequiredAndKeepsTheDish(string? name)
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, name, "Soup", 10m, null), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NameRequired");
        soup.Name.Should().Be("Tomato soup");
    }

    [Theory]
    [Trait("Rule", "R13")]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(null, true)]
    public async Task Given_ActiveDish_When_UpdatingWithActiveFlag_Then_AppliesItOnlyWhenGiven(bool? isActive, bool expected)
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Tomato soup", "Soup", 10m, isActive), CancellationToken.None);

        result.Value.IsActive.Should().Be(expected);
    }

    [Fact]
    public async Task Given_StoreRefusesTheUpdate_When_Updating_Then_ReturnsTheStoreErrorAndDoesNotSave()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menuItems = new FakeMenuItemRepository(soup) { NextUpdateError = ConcurrencyErrors.Conflict };
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(menuItems, unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Tomato soup", "Soup", 11m, null), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveFails_When_Updating_Then_ReturnsTheSaveError()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var unitOfWork = new FakeUnitOfWork { NextSaveError = ConcurrencyErrors.Conflict };
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Tomato soup", "Soup", 11m, null), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_NullCommand_When_Updating_Then_Throws()
    {
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(), new FakeUnitOfWork());

        var update = () => handler.HandleAsync(null!, CancellationToken.None);

        await update.Should().ThrowAsync<ArgumentNullException>();
    }
}
