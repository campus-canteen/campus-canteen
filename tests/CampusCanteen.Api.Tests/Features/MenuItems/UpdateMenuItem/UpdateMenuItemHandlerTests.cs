using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.MenuItems.UpdateMenuItem;

public class UpdateMenuItemHandlerTests
{
    [Fact]
    public async Task Given_ExistingDish_When_Updating_Then_ChangesItSavesOnceAndReturnsIt()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Lentil soup", "Starter", 13m, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.Name.Should().Be("Lentil soup");
        soup.Category.Should().Be("Starter");
        soup.Price.Amount.Should().Be(13m);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R21")]
    [Trait("Rule", "R22")]
    public async Task Given_NoDescriptionOrAllergens_When_Updating_Then_KeepsTheDishOwn()
    {
        var pie = MenuItem.Create("Apple pie", "Dessert", Price.Create(7m).Value, description: "Apples", allergens: Allergens.Gluten).Value;
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(pie), TestAudit.Trail(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(pie.Id, "Apple pie", "Dessert", 8m, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.Description.Should().Be("Apples");
        result.Value.Allergens.Should().Equal("Gluten");
        pie.Price.Amount.Should().Be(8m);
    }

    [Fact]
    [Trait("Rule", "R21")]
    [Trait("Rule", "R22")]
    public async Task Given_NewDescriptionAndAllergens_When_Updating_Then_ReplacesThem()
    {
        var pie = MenuItem.Create("Apple pie", "Dessert", Price.Create(7m).Value, description: "Apples", allergens: Allergens.Gluten).Value;
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(pie), TestAudit.Trail(), new FakeUnitOfWork());
        var command = new UpdateMenuItemCommand(pie.Id, "Apple pie", "Dessert", 7m, null, " Apples and cinnamon ", ["Milk", "eggs"]) { ByAccountId = TestAudit.Actor };

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.Value.Description.Should().Be("Apples and cinnamon");
        result.Value.Allergens.Should().Equal("Eggs", "Milk");
        pie.Allergens.Should().Be(Allergens.Eggs | Allergens.Milk);
    }

    [Fact]
    [Trait("Rule", "R21")]
    [Trait("Rule", "R22")]
    public async Task Given_EmptyDescriptionAndAllergens_When_Updating_Then_ClearsThem()
    {
        var pie = MenuItem.Create("Apple pie", "Dessert", Price.Create(7m).Value, description: "Apples", allergens: Allergens.Gluten).Value;
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(pie), TestAudit.Trail(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(pie.Id, "Apple pie", "Dessert", 7m, null, string.Empty, []) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.Description.Should().BeEmpty();
        result.Value.Allergens.Should().BeEmpty();
        pie.Allergens.Should().Be(Allergens.None);
    }

    [Fact]
    [Trait("Rule", "R22")]
    public async Task Given_AnAllergenNotOnTheList_When_Updating_Then_ReturnsUnknownAllergenAndChangesNothing()
    {
        var pie = MenuItem.Create("Apple pie", "Dessert", Price.Create(7m).Value, allergens: Allergens.Gluten).Value;
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(pie), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(pie.Id, "Pie", "Dessert", 9m, false, null, ["Cinnamon"]) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.UnknownAllergen");
        pie.Name.Should().Be("Apple pie");
        pie.Allergens.Should().Be(Allergens.Gluten);
        pie.IsActive.Should().BeTrue();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R21")]
    public async Task Given_DescriptionTooLong_When_Updating_Then_ReturnsDescriptionTooLongAndChangesNothing()
    {
        var pie = MenuItem.Create("Apple pie", "Dessert", Price.Create(7m).Value, description: "Apples").Value;
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(pie), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(pie.Id, "Pie", "Dessert", 9m, false, new string('a', 301)) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.DescriptionTooLong");
        pie.Name.Should().Be("Apple pie");
        pie.Description.Should().Be("Apples");
        pie.IsActive.Should().BeTrue();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_UnknownId_When_Updating_Then_ReturnsNotFound()
    {
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(), TestAudit.Trail(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(Guid.CreateVersion7(), "Soup", "Soup", 10m, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NotFound");
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_PriceNotAboveZero_When_Updating_Then_ReturnsInvalidPriceAndKeepsTheDish()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Tomato soup", "Soup", -1m, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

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
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup, pasta), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(pasta.Id, "tomato SOUP", "Soup", 99m, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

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
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), TestAudit.Trail(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "TOMATO soup", "Soup", 10m, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.Name.Should().Be("TOMATO soup");
    }

    [Theory]
    [Trait("Rule", "R12")]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Given_NoName_When_Updating_Then_ReturnsNameRequiredAndKeepsTheDish(string? name)
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), TestAudit.Trail(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, name, "Soup", 10m, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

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
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), TestAudit.Trail(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Tomato soup", "Soup", 10m, isActive) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.IsActive.Should().Be(expected);
    }

    [Fact]
    public async Task Given_StoreRefusesTheUpdate_When_Updating_Then_ReturnsTheStoreErrorAndDoesNotSave()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menuItems = new FakeMenuItemRepository(soup) { NextUpdateError = ConcurrencyErrors.Conflict };
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateMenuItemHandler(menuItems, TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Tomato soup", "Soup", 11m, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveFails_When_Updating_Then_ReturnsTheSaveError()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var unitOfWork = new FakeUnitOfWork { NextSaveError = ConcurrencyErrors.Conflict };
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(soup), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(soup.Id, "Tomato soup", "Soup", 11m, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_NullCommand_When_Updating_Then_Throws()
    {
        var handler = new UpdateMenuItemHandler(new FakeMenuItemRepository(), TestAudit.Trail(), new FakeUnitOfWork());

        var update = () => handler.HandleAsync(null!, CancellationToken.None);

        await update.Should().ThrowAsync<ArgumentNullException>();
    }
}
