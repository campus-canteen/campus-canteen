using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Auth.SignIn;
using CampusCanteen.Api.Features.Carts.GetCart;
using CampusCanteen.Api.Features.Carts.SaveCart;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Orders.RateOrderDishes;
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
    /// <summary>Sign-up with a code (R24, D53): ask for the code, then verify it. The old <c>/register</c> is retired (EV2).</summary>
    public const string RegisterCode = "/api/v1/accounts/register/code";

    public const string RegisterVerify = "/api/v1/accounts/register/verify";
    public const string SignIn = "/api/v1/auth/sign-in";
    public const string SignOut = "/api/v1/auth/sign-out";
    public const string Me = "/api/v1/auth/me";

    /// <summary>The administrator's staff accounts (R18): list and create; <see cref="StaffAccount"/> updates one.</summary>
    public const string Staff = "/api/v1/accounts/staff";

    public static string StaffAccount(Guid id) => $"{Staff}/{id}";

    /// <summary>The administrator sets a staff account's password (R26, D58).</summary>
    public static string StaffPassword(Guid id) => $"{Staff}/{id}/password";

    /// <summary>The signed-in account changes its own password (R26, D58).</summary>
    public const string MyPassword = "/api/v1/me/password";

    /// <summary>A student's forgotten password (R25, D58): ask for a code, then reset with it.</summary>
    public const string PasswordResetCode = "/api/v1/accounts/password/reset/code";

    public const string PasswordReset = "/api/v1/accounts/password/reset";

    /// <summary><c>GetMyOrders</c>: the signed-in student's orders.</summary>
    public const string MyOrders = "/api/v1/me/orders";

    /// <summary><c>GetMyWallet</c> (route 43, D66): the signed-in student's balance and history.</summary>
    public const string MyWallet = "/api/v1/me/wallet";

    /// <summary><c>GetMySpending</c> (route 55, R38): what the signed-in student paid; <see cref="MySpendingFor"/> adds the period.</summary>
    public const string MySpending = "/api/v1/me/spending";

    /// <summary><c>GetMySpending</c> for the menu dates <paramref name="from"/> to <paramref name="to"/>, both included.</summary>
    public static string MySpendingFor(DateOnly from, DateOnly to) => $"{MySpending}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";

    /// <summary>The signed-in account itself: <c>DeleteMyAccount</c> (route 52, D68) deletes it.</summary>
    public const string MeRoot = "/api/v1/me";

    /// <summary><c>GetMyProfile</c> and <c>UpdateMyProfile</c> (routes 49 and 50, D68).</summary>
    public const string MyProfile = "/api/v1/me/profile";

    /// <summary><c>GetMyNotifications</c> (route 56, D70): the signed-in student's notifications.</summary>
    public const string MyNotifications = "/api/v1/me/notifications";

    /// <summary><c>MarkNotificationsRead</c> (route 57, D70).</summary>
    public const string MyNotificationsRead = "/api/v1/me/notifications/read";

    /// <summary><c>GetMyWaitlist</c>, <c>JoinWaitlist</c> and <c>LeaveWaitlist</c> (routes 58 to 60, D70).</summary>
    public const string MyWaitlist = "/api/v1/me/waitlist";

    /// <summary><c>GetMyFavourites</c> (route 61, R43); <c>StarDish</c> and <c>UnstarDish</c> (62, 63) add <c>/{menuItemId}</c>.</summary>
    public const string MyFavourites = "/api/v1/me/favourites";

    /// <summary><c>GetMySessions</c> and <c>SignOutEverywhere</c> (routes 64, 66, R44); <c>EndMySession</c> (65) adds <c>/{id}</c>.</summary>
    public const string MySessions = "/api/v1/me/sessions";

    /// <summary><c>GetAuditLog</c> (route 67, R45): one page of the audit log for a period.</summary>
    public static string AuditLog(DateOnly from, DateOnly to, int page = 1) => $"/api/v1/audit?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&page={page}";

    /// <summary><c>ExportAuditLog</c> (route 68, R45): the audit log of a period as a CSV file.</summary>
    public static string AuditExport(DateOnly from, DateOnly to) => $"/api/v1/audit/export?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";

    /// <summary><c>GetMyData</c> (route 51, D68): the student's data as a JSON file.</summary>
    public const string MyData = "/api/v1/me/data";

    /// <summary><c>GetStudentAccounts</c> (route 53, D68): the administrator's student list.</summary>
    public const string Students = "/api/v1/accounts/students";

    /// <summary><c>UpdateStudentAccount</c> (route 54, D68): deactivates or reactivates a student.</summary>
    public static string StudentAccount(Guid id) => $"{Students}/{id}";

    /// <summary><c>StartCardTopUp</c> (route 46, D67): the signed-in student gets a checkout page to pay on.</summary>
    public const string CardTopUps = "/api/v1/me/wallet/card-top-ups";

    /// <summary><c>ConfirmCardTopUp</c> (route 47, D67): Stripe's signed events.</summary>
    public const string StripeWebhook = "/api/v1/payments/stripe/webhook";

    /// <summary><c>TopUpWallet</c> (route 44, D66): the counter credits cash to a student's wallet.</summary>
    public const string TopUps = "/api/v1/wallets/top-ups";

    /// <summary><c>PayOutWallet</c> (route 45, D66): the counter pays a student's whole balance out.</summary>
    public const string Payouts = "/api/v1/wallets/payouts";

    /// <summary><c>SaveCart</c> (route 36, D60): the signed-in student's whole cart of one day.</summary>
    public const string Cart = "/api/v1/cart";

    /// <summary><c>GetCart</c> (route 35) for <paramref name="date"/>.</summary>
    public static string CartOn(DateOnly date) => $"{Cart}?date={date:yyyy-MM-dd}";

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

    /// <summary>
    /// One portion of <paramref name="dishId"/> in the 12:00 slot, for the student <paramref name="client"/> is signed in as,
    /// paid by <paramref name="payment"/> (none is <c>AtCounter</c>, R32).
    /// </summary>
    public static async Task<PlaceOrderResponse> PlaceOrderAsync(this HttpClient client, DateOnly date, Guid dishId, string? payment = null)
    {
        var response = await client.PostAsJsonAsync(Orders, OrderRequest(date, dishId) with { Payment = payment });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
    }

    /// <summary>
    /// An order of several dishes in the 12:00 slot, each a dish and its quantity, paid by <paramref name="payment"/>
    /// (<c>null</c> is <c>AtCounter</c>, R32). One order holds at most 2 of a menu's 10 portions of a dish (R29).
    /// </summary>
    public static async Task<PlaceOrderResponse> PlaceOrderAsync(
        this HttpClient client,
        DateOnly date,
        string? payment,
        params (Guid DishId, int Quantity)[] lines)
    {
        var request = new PlaceOrderRequest(
            date,
            new TimeOnly(12, 0),
            [.. lines.Select(line => new PlaceOrderLineRequest(line.DishId, line.Quantity))],
            Payment: payment);
        var response = await client.PostAsJsonAsync(Orders, request);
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

    /// <summary><c>SaveCart</c> (R28): the day's window (or none) and its full lines, each a dish and its quantity.</summary>
    public static Task<HttpResponseMessage> SaveCartAsync(
        this HttpClient client,
        DateOnly date,
        TimeOnly? pickupStart,
        params (Guid DishId, int Quantity)[] lines) =>
        client.PutAsJsonAsync(
            Cart,
            new SaveCartRequest(date, pickupStart, [.. lines.Select(line => new SaveCartLineRequest(line.DishId, line.Quantity))]));

    /// <summary><c>GetCart</c>: the signed-in student's cart for <paramref name="date"/>.</summary>
    public static async Task<GetCartResponse> GetCartAsync(this HttpClient client, DateOnly date) =>
        (await client.GetFromJsonAsync<GetCartResponse>(CartOn(date)))!;

    public static Task<HttpResponseMessage> CancelOrderAsync(this HttpClient client, Guid orderId) =>
        client.PostAsync($"{Orders}/{orderId}/cancel", content: null);

    public static Task<HttpResponseMessage> MarkPickedUpAsync(this HttpClient client, Guid orderId) =>
        client.PostAsync($"{Orders}/{orderId}/pickup", content: null);

    public static Task<HttpResponseMessage> MarkNoShowAsync(this HttpClient client, Guid orderId) =>
        client.PostAsync($"{Orders}/{orderId}/no-show", content: null);

    public static Task<HttpResponseMessage> UndoOrderMarkAsync(this HttpClient client, Guid orderId) =>
        client.PostAsync($"{Orders}/{orderId}/undo-mark", content: null);

    /// <summary><c>RateOrderDishes</c> (route 42, R31): the signed-in student's ratings of dishes of the order.</summary>
    public static string Ratings(Guid orderId) => $"{Orders}/{orderId}/ratings";

    public static Task<HttpResponseMessage> RateAsync(this HttpClient client, Guid orderId, params (Guid DishId, bool Liked)[] ratings) =>
        client.PutAsJsonAsync(
            Ratings(orderId),
            new RateOrderDishesRequest([.. ratings.Select(rating => new RateOrderDishRequest(rating.DishId, rating.Liked))]));


    /// <summary>The id of the account <paramref name="client"/> is signed in as (<c>GET /auth/me</c>).</summary>
    public static async Task<Guid> AccountIdAsync(this HttpClient client) =>
        (await client.GetFromJsonAsync<AccountResponse>(Me))!.Id;

    /// <summary>Signs in; the client keeps the cookie for its next requests.</summary>
    public static Task<HttpResponseMessage> SignInAsync(
        this HttpClient client, string email, string password = "correct-horse", string? code = null) =>
        client.PostAsJsonAsync(SignIn, new SignInRequest(email, password, code));
}
