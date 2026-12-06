using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.GetDailyMenuById;

public class GetDailyMenuByIdHandlerTests
{
    [Fact]
    public async Task Given_ExistingMenu_When_GettingById_Then_ReturnsItWithEntriesAndSlots()
    {
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 3), Guid.CreateVersion7());
        var handler = new GetDailyMenuByIdHandler(new FakeDailyMenuRepository(menu), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetDailyMenuByIdQuery(menu.Id), CancellationToken.None);

        result.Value.Id.Should().Be(menu.Id);
        result.Value.Entries.Should().ContainSingle();
        result.Value.Slots.Should().ContainSingle().Which.Capacity.Should().Be(20);
    }

    [Fact]
    public async Task Given_UnknownId_When_GettingById_Then_ReturnsNotFound()
    {
        var handler = new GetDailyMenuByIdHandler(new FakeDailyMenuRepository(), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetDailyMenuByIdQuery(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    public async Task Given_NullQuery_When_GettingById_Then_Throws()
    {
        var handler = new GetDailyMenuByIdHandler(new FakeDailyMenuRepository(), TestCanteenOptions.Default);

        var get = () => handler.HandleAsync(null!, CancellationToken.None);

        await get.Should().ThrowAsync<ArgumentNullException>();
    }
}
