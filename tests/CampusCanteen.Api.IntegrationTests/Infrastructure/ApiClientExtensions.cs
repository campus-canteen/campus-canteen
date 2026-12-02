using CampusCanteen.Api.Features.Accounts.RegisterStudent;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Auth.SignIn;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Orders.UpdateOrder;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Request shortcuts for arranging a test through the API itself. Each needs a client signed in with the role the route
/// asks for (<see cref="CanteenApiFactoryBase.CreateClientAsAsync"/>): dishes and menus the manager, orders a student.
/// </summary>
public static class ApiClientExtensions
{
    public const string MenuItems = "/api/v1/menu-items";
    public const string DailyMenus = "/api/v1/daily-menus";
    public const string Orders = "/api/v1/orders";
    public const string Register = "/api/v1/accounts/register";

    /// <summary>Sign-up with a code (R24, D53): ask for the code, then verify it.</summary>
    public const string RegisterCode = "/api/v1/accounts/register/code";

    public const string RegisterVerify = "/api/v1/accounts/register/verify";
    public const string SignIn = "/api/v1/auth/sign-in";
    public const string SignOut = "/api/v1/auth/sign-out";
    public const string Me = "/api/v1/auth/me";

    /// <summary>The administrator's staff accounts (R18): list and create; <see cref="StaffAccount"/> updates one.</summary>
    public const string Staff = "/api/v1/accounts/staff";

    public static string StaffAccount(Guid id) => $"{Staff}/{id}";

    /// <summary><c>GetMyOrders</c>: the signed-in student's orders.</summary>
    public const string MyOrders = "/api/v1/me/orders";

    /// <summary><c>GetDailyReport</c> for <paramref name="date"/>.</summary>
    public static string DailyReport(DateOnly date) => $"/api/v1/reports/daily?date={date:yyyy-MM-dd}";

    /// <summary><c>GetPeriodReport</c> for <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static string PeriodReport(DateOnly from, DateOnly to) =>
        $"/api/v1/reports/period?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";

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

    public static PlaceOrderRequest OrderRequest(DateOnly date, Guid dishId) =>
        new(date, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dishId, 1)]);

    /// <summary>One portion of <paramref name="dishId"/> in the 12:00 slot, for the student <paramref name="client"/> is signed in as.</summary>
    public static async Task<PlaceOrderResponse> PlaceOrderAsync(this HttpClient client, DateOnly date, Guid dishId)
    {
        var response = await client.PostAsJsonAsync(Orders, OrderRequest(date, dishId));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
    }

    /// <summary><c>UpdateOrder</c> (R20): the order's window and its full new lines, each a dish and its quantity.</summary>
    public static Task<HttpResponseMessage> UpdateOrderAsync(
        this HttpClient client,
        Guid orderId,
        TimeOnly pickupStart,
        params (Guid DishId, int Quantity)[] lines) =>
        client.PutAsJsonAsync(
            $"{Orders}/{orderId}",
            new UpdateOrderRequest(pickupStart, [.. lines.Select(line => new UpdateOrderLineRequest(line.DishId, line.Quantity))]));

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

    /// <summary>The id of the account <paramref name="client"/> is signed in as (<c>GET /auth/me</c>).</summary>
    public static async Task<Guid> AccountIdAsync(this HttpClient client) =>
        (await client.GetFromJsonAsync<AccountResponse>(Me))!.Id;

    /// <summary>Signs in; the client keeps the cookie for its next requests.</summary>
    public static Task<HttpResponseMessage> SignInAsync(
        this HttpClient client, string email, string password = "correct-horse", string? code = null) =>
        client.PostAsJsonAsync(SignIn, new SignInRequest(email, password, code));
}
