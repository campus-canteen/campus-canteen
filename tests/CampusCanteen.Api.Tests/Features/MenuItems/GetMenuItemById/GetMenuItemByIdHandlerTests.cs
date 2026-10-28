using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

namespace CampusCanteen.Api.Tests.Features.MenuItems.GetMenuItemById;

public class GetMenuItemByIdHandlerTests
{
    [Fact]
    public async Task Given_ExistingDish_When_GettingById_Then_ReturnsIt()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var handler = new GetMenuItemByIdHandler(new FakeMenuItemRepository(soup));

        var result = await handler.HandleAsync(new GetMenuItemByIdQuery(soup.Id), CancellationToken.None);

        result.Value.Id.Should().Be(soup.Id);
        result.Value.Name.Should().Be("Tomato soup");
    }

    [Fact]
    public async Task Given_UnknownId_When_GettingById_Then_ReturnsNotFound()
    {
        var handler = new GetMenuItemByIdHandler(new FakeMenuItemRepository());

        var result = await handler.HandleAsync(new GetMenuItemByIdQuery(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NotFound");
    }

    [Fact]
    public async Task Given_NullQuery_When_GettingById_Then_Throws()
    {
        var handler = new GetMenuItemByIdHandler(new FakeMenuItemRepository());

        var get = () => handler.HandleAsync(null!, CancellationToken.None);

        await get.Should().ThrowAsync<ArgumentNullException>();
    }
}
