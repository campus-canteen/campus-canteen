using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>Request shortcuts for arranging a test through the API itself.</summary>
public static class ApiClientExtensions
{
    public const string MenuItems = "/api/v1/menu-items";
    public const string DailyMenus = "/api/v1/daily-menus";

    public static async Task<CreateMenuItemResponse> CreateMenuItemAsync(this HttpClient client, string name, decimal price = 10m)
    {
        var response = await client.PostAsJsonAsync(MenuItems, new CreateMenuItemRequest(name, "Soup", price));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateMenuItemResponse>())!;
    }

    public static async Task<PublishDailyMenuResponse> PublishMenuAsync(this HttpClient client, DateOnly date, params Guid[] dishIds)
    {
        var response = await client.PostAsJsonAsync(DailyMenus, PublishRequest(date, dishIds));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PublishDailyMenuResponse>())!;
    }

    /// <summary>10 portions of each dish and one 12:00-12:15 slot for 20.</summary>
    public static PublishDailyMenuRequest PublishRequest(DateOnly date, params Guid[] dishIds) =>
        new(date, [.. dishIds.Select(id => new MenuEntryRequest(id, 10))], [Noon()]);

    public static PickupSlotRequest Noon(int capacity = 20) => new(new TimeOnly(12, 0), new TimeOnly(12, 15), capacity);
}
