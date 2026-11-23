using CampusCanteen.Api.Features.Accounts.RegisterStudent;
using CampusCanteen.Api.Features.Auth.SignIn;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.Orders.PlaceOrder;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>Request shortcuts for arranging a test through the API itself.</summary>
public static class ApiClientExtensions
{
    public const string MenuItems = "/api/v1/menu-items";
    public const string DailyMenus = "/api/v1/daily-menus";
    public const string Orders = "/api/v1/orders";
    public const string Register = "/api/v1/accounts/register";
    public const string SignIn = "/api/v1/auth/sign-in";
    public const string SignOut = "/api/v1/auth/sign-out";
    public const string Me = "/api/v1/auth/me";

    /// <summary><c>GetMyOrders</c>: a student's orders.</summary>
    public static string StudentOrders(Guid studentId) => $"/api/v1/students/{studentId}/orders";

    /// <summary><c>GetDailyReport</c> for <paramref name="date"/>.</summary>
    public static string DailyReport(DateOnly date) => $"/api/v1/reports/daily?date={date:yyyy-MM-dd}";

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

    public static PlaceOrderRequest OrderRequest(Guid studentId, DateOnly date, Guid dishId) =>
        new(studentId, date, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dishId, 1)]);

    /// <summary>One portion of <paramref name="dishId"/> in the 12:00 slot.</summary>
    public static async Task<PlaceOrderResponse> PlaceOrderAsync(this HttpClient client, Guid studentId, DateOnly date, Guid dishId)
    {
        var response = await client.PostAsJsonAsync(Orders, OrderRequest(studentId, date, dishId));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
    }

    public static Task<HttpResponseMessage> CancelOrderAsync(this HttpClient client, Guid orderId) =>
        client.PostAsync($"{Orders}/{orderId}/cancel", content: null);

    public static Task<HttpResponseMessage> MarkPickedUpAsync(this HttpClient client, Guid orderId) =>
        client.PostAsync($"{Orders}/{orderId}/pickup", content: null);

    public static Task<HttpResponseMessage> MarkNoShowAsync(this HttpClient client, Guid orderId) =>
        client.PostAsync($"{Orders}/{orderId}/no-show", content: null);

    /// <summary>Registers a student (it does not sign in).</summary>
    public static async Task RegisterStudentAsync(this HttpClient client, string email, string password = "correct-horse")
    {
        var response = await client.PostAsJsonAsync(Register, new RegisterStudentRequest(email, "Ana Pop", password));
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Signs in; the client keeps the cookie for its next requests.</summary>
    public static Task<HttpResponseMessage> SignInAsync(this HttpClient client, string email, string password = "correct-horse") =>
        client.PostAsJsonAsync(SignIn, new SignInRequest(email, password));
}
