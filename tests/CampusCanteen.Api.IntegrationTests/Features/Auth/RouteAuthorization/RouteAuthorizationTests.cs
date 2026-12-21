namespace CampusCanteen.Api.IntegrationTests.Features.Auth.RouteAuthorization;

/// <summary>
/// D42 on every route (README §7, *Who may call it*): without a cookie a protected route answers 401
/// <c>Auth.SignInRequired</c>, a role it is not for answers 403 <c>Auth.Forbidden</c>, and a role it is for gets past
/// authorization to the slice. The requests carry an empty body and unknown ids, so whatever the slice answers, nothing
/// is stored. The table below is the access matrix: a route missing from it is a route nobody decided on.
/// </summary>
public sealed class RouteAuthorizationTests : IDisposable
{
    private const string AnyRole = "AnyRole";
    private const string Open = "Open";
    private static readonly string Id = "019a0000-0000-7000-8000-000000000001";

    private static readonly (string Method, string Url, string Who)[] Routes =
    [
        ("POST", "/api/v1/accounts/register/code", Open),
        ("POST", "/api/v1/accounts/register/verify", Open),
        ("POST", "/api/v1/accounts/password/reset/code", Open),
        ("POST", "/api/v1/accounts/password/reset", Open),
        ("POST", "/api/v1/auth/sign-in", Open),
        ("POST", "/api/v1/auth/sign-out", Open),
        ("GET", "/api/v1/canteen/settings", Open),
        ("POST", "/api/v1/payments/stripe/webhook", Open),
        ("GET", "/api/v1/auth/me", AnyRole),
        ("PUT", "/api/v1/me/password", AnyRole),
        ("GET", "/api/v1/me/profile", AnyRole),
        ("PUT", "/api/v1/me/profile", AnyRole),
        ("GET", "/api/v1/me/sessions", AnyRole),
        ("DELETE", $"/api/v1/me/sessions/{Id}", AnyRole),
        ("DELETE", "/api/v1/me/sessions", AnyRole),
        ("GET", "/api/v1/me/data", nameof(AccountRole.Student)),
        ("DELETE", "/api/v1/me", nameof(AccountRole.Student)),
        ("GET", "/api/v1/menu-items", AnyRole),
        ("GET", $"/api/v1/menu-items/{Id}", AnyRole),
        ("GET", "/api/v1/daily-menus", AnyRole),
        ("GET", $"/api/v1/daily-menus/{Id}", AnyRole),
        ("GET", "/api/v1/daily-menus/by-date/2026-11-02", AnyRole),
        ("POST", "/api/v1/menu-items", nameof(AccountRole.Manager)),
        ("PUT", $"/api/v1/menu-items/{Id}", nameof(AccountRole.Manager)),
        ("DELETE", $"/api/v1/menu-items/{Id}", nameof(AccountRole.Manager)),
        ("POST", "/api/v1/daily-menus", nameof(AccountRole.Manager)),
        ("PUT", $"/api/v1/daily-menus/{Id}", nameof(AccountRole.Manager)),
        ("DELETE", $"/api/v1/daily-menus/{Id}", nameof(AccountRole.Manager)),
        ("GET", "/api/v1/reports/daily?date=2026-11-02", nameof(AccountRole.Manager)),
        ("GET", "/api/v1/reports/period?from=2026-11-02&to=2026-11-02", nameof(AccountRole.Manager)),
        ("GET", "/api/v1/menu/forecast?days=5", nameof(AccountRole.Manager)),
        ("GET", "/api/v1/menu/forecast/accuracy?days=10", nameof(AccountRole.Manager)),
        ("GET", "/api/v1/menu/forecast/backtest?weeks=6", nameof(AccountRole.Manager)),
        ("GET", "/api/menu/forecast?days=5", nameof(AccountRole.Manager)),
        ("GET", "/api/v1/forecast/logs?from=2026-11-02&to=2026-11-02", nameof(AccountRole.Administrator)),
        ("GET", "/api/v1/audit?from=2026-11-02&to=2026-11-02", nameof(AccountRole.Administrator)),
        ("GET", "/api/v1/audit/export?from=2026-11-02&to=2026-11-02", nameof(AccountRole.Administrator)),
        ("POST", "/api/v1/orders", nameof(AccountRole.Student)),
        ("PUT", $"/api/v1/orders/{Id}", nameof(AccountRole.Student)),
        ("POST", $"/api/v1/orders/{Id}/cancel", nameof(AccountRole.Student)),
        ("GET", "/api/v1/me/orders", nameof(AccountRole.Student)),
        ("GET", "/api/v1/me/wallet", nameof(AccountRole.Student)),
        ("GET", "/api/v1/me/spending?from=2026-11-02&to=2026-11-02", nameof(AccountRole.Student)),
        ("POST", "/api/v1/me/wallet/card-top-ups", nameof(AccountRole.Student)),
        ("GET", "/api/v1/me/notifications", nameof(AccountRole.Student)),
        ("POST", "/api/v1/me/notifications/read", nameof(AccountRole.Student)),
        ("GET", "/api/v1/me/waitlist?date=2026-11-02", nameof(AccountRole.Student)),
        ("PUT", "/api/v1/me/waitlist", nameof(AccountRole.Student)),
        ("DELETE", $"/api/v1/me/waitlist?date=2026-11-02&menuItemId={Id}", nameof(AccountRole.Student)),
        ("GET", "/api/v1/me/favourites", nameof(AccountRole.Student)),
        ("PUT", $"/api/v1/me/favourites/{Id}", nameof(AccountRole.Student)),
        ("DELETE", $"/api/v1/me/favourites/{Id}", nameof(AccountRole.Student)),
        ("PUT", $"/api/v1/orders/{Id}/ratings", nameof(AccountRole.Student)),
        ("GET", "/api/v1/cart?date=2026-11-02", nameof(AccountRole.Student)),
        ("PUT", "/api/v1/cart", nameof(AccountRole.Student)),
        ("GET", "/api/v1/orders?date=2026-11-02", nameof(AccountRole.CounterStaff)),
        ("POST", $"/api/v1/orders/{Id}/pickup", nameof(AccountRole.CounterStaff)),
        ("POST", $"/api/v1/orders/{Id}/no-show", nameof(AccountRole.CounterStaff)),
        ("POST", $"/api/v1/orders/{Id}/undo-mark", nameof(AccountRole.CounterStaff)),
        ("POST", "/api/v1/wallets/top-ups", nameof(AccountRole.CounterStaff)),
        ("POST", "/api/v1/wallets/payouts", nameof(AccountRole.CounterStaff)),
        ("GET", "/api/v1/accounts/staff", nameof(AccountRole.Administrator)),
        ("POST", "/api/v1/accounts/staff", nameof(AccountRole.Administrator)),
        ("PUT", $"/api/v1/accounts/staff/{Id}", nameof(AccountRole.Administrator)),
        ("PUT", $"/api/v1/accounts/staff/{Id}/password", nameof(AccountRole.Administrator)),
        ("GET", "/api/v1/accounts/students", nameof(AccountRole.Administrator)),
        ("PUT", $"/api/v1/accounts/students/{Id}", nameof(AccountRole.Administrator)),
    ];

    private readonly CanteenApiFactory _factory = new();

    public static TheoryData<string, string> ProtectedRoutes() =>
        RouteData(Routes.Where(route => route.Who != Open));

    public static TheoryData<string, string> OpenRoutes() =>
        RouteData(Routes.Where(route => route.Who == Open));

    /// <summary>Every route paired with every role it is not for.</summary>
    public static TheoryData<string, string, AccountRole> RefusedRoles() =>
        RoleData(
            from route in Routes
            where route.Who is not (Open or AnyRole)
            from role in Enum.GetValues<AccountRole>()
            where role.ToString() != route.Who
            select (route.Method, route.Url, role));

    /// <summary>Every route paired with every role it is for: all four for <see cref="AnyRole"/>, else its one role.</summary>
    public static TheoryData<string, string, AccountRole> AllowedRoles() =>
        RoleData(
            from route in Routes
            where route.Who != Open
            from role in Enum.GetValues<AccountRole>()
            where route.Who == AnyRole || role.ToString() == route.Who
            select (route.Method, route.Url, role));

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Given_NoCookie_When_CallingAProtectedRoute_Then_Returns401SignInRequiredAndStoresNothing(string method, string url)
    {
        using var client = _factory.CreateClient();

        var response = await client.SendAsync(Request(method, url));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.SignInRequired");
        (await StoredRowsAsync()).Should().Be(0);
    }

    [Theory]
    [MemberData(nameof(RefusedRoles))]
    public async Task Given_ARoleTheRouteIsNotFor_When_CallingIt_Then_Returns403ForbiddenAndStoresNothing(string method, string url, AccountRole role)
    {
        var client = await _factory.CreateClientAsAsync(role);

        var response = await client.SendAsync(Request(method, url));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.Forbidden");
        (await StoredRowsAsync()).Should().Be(0);
    }

    [Theory]
    [MemberData(nameof(AllowedRoles))]
    public async Task Given_ARoleTheRouteIsFor_When_CallingIt_Then_TheSliceAnswersAndStoresNothing(string method, string url, AccountRole role)
    {
        var client = await _factory.CreateClientAsAsync(role);

        var response = await client.SendAsync(Request(method, url));

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        (await response.ReadProblemCodeOrNullAsync()).Should().NotBe("Auth.SignInRequired").And.NotBe("Auth.Forbidden");
        (await StoredRowsAsync()).Should().Be(0);
    }

    [Theory]
    [MemberData(nameof(OpenRoutes))]
    public async Task Given_NoCookie_When_CallingAnOpenRoute_Then_TheSliceAnswersAndStoresNothing(string method, string url)
    {
        using var client = _factory.CreateClient();

        var response = await client.SendAsync(Request(method, url));

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        (await response.ReadProblemCodeOrNullAsync()).Should().NotBe("Auth.SignInRequired").And.NotBe("Auth.Forbidden");
        (await StoredRowsAsync()).Should().Be(0);
    }

    public void Dispose() => _factory.Dispose();

    private static TheoryData<string, string> RouteData(IEnumerable<(string Method, string Url, string Who)> routes)
    {
        var data = new TheoryData<string, string>();
        foreach (var (method, url, _) in routes)
        {
            data.Add(method, url);
        }

        return data;
    }

    private static TheoryData<string, string, AccountRole> RoleData(IEnumerable<(string Method, string Url, AccountRole Role)> cases)
    {
        var data = new TheoryData<string, string, AccountRole>();
        foreach (var (method, url, role) in cases)
        {
            data.Add(method, url, role);
        }

        return data;
    }

    /// <summary>An empty JSON object as the body of a write, so a slice that gets the request refuses it with a 400.</summary>
    private static HttpRequestMessage Request(string method, string url) => new(new HttpMethod(method), url)
    {
        Content = method is "POST" or "PUT" ? JsonContent.Create(new { }) : null,
    };

    /// <summary>
    /// Dishes, menus, orders, sign-ups, carts, password resets, dish ratings, wallets, notifications, waitlist entries and starred dishes: the rows a refused or empty request must not create (accounts and their sessions, R44, are the test's own).
    /// </summary>
    private Task<int> StoredRowsAsync() => _factory.InDatabaseAsync(async db =>
        await db.MenuItems.CountAsync() + await db.DailyMenus.CountAsync() + await db.Orders.CountAsync()
        + await db.PendingRegistrations.CountAsync() + await db.Carts.CountAsync() + await db.PendingPasswordResets.CountAsync()
        + await db.DishRatings.CountAsync() + await db.Wallets.CountAsync()
        + await db.Notifications.CountAsync() + await db.WaitlistEntries.CountAsync() + await db.FavouriteDishes.CountAsync()
        + await db.AuditEntries.CountAsync());
}
