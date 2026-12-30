using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Email;
using CampusCanteen.Api.Common.Notifications;
using CampusCanteen.Api.Common.Payments;
using CampusCanteen.Api.Features.Accounts;
using CampusCanteen.Api.Features.Accounts.SeedAccounts;
using CampusCanteen.Api.Features.Audit;
using CampusCanteen.Api.Features.Auth;
using CampusCanteen.Api.Features.Canteen;
using CampusCanteen.Api.Features.Carts;
using CampusCanteen.Api.Features.DailyMenus;
using CampusCanteen.Api.Features.Dev;
using CampusCanteen.Api.Features.Favourites;
using CampusCanteen.Api.Features.Forecast;
using CampusCanteen.Api.Features.Forecast.GetDemandForecast;
using CampusCanteen.Api.Features.MenuItems;
using CampusCanteen.Api.Features.Notifications;
using CampusCanteen.Api.Features.Orders;
using CampusCanteen.Api.Features.Reports;
using CampusCanteen.Api.Features.Sessions;
using CampusCanteen.Api.Features.Waitlists;
using CampusCanteen.Api.Features.Wallets;
using CampusCanteen.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Development's staff accounts and their credentials, generated per machine and never tracked (D69, F8).
builder.Configuration.AddDevAccountsFile(builder.Environment);

// Unhandled exceptions and empty error responses (e.g. an unknown route) also come back as ProblemDetails.
// Errors the framework produces (binding failure, unknown route, crash) get a stable code too, so every error
// response carries one (README §7).
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = RequestErrors.AddHttpLayerCode);

// Every clock-dependent rule reads the time from here, never from DateTime (README §5).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptions<CanteenOptions>()
    .BindConfiguration(CanteenOptions.SectionName)
    .ValidateDataAnnotations()
    .Validate(
        options => TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _),
        $"{CanteenOptions.SectionName}:{nameof(CanteenOptions.TimeZone)} must be a time-zone id known to this machine.")
    .Validate(
        options => options.HasWholePickupWindows(),
        $"{CanteenOptions.SectionName}:{nameof(CanteenOptions.PickupEndLocal)} must be after {nameof(CanteenOptions.PickupStartLocal)}, "
            + $"and the pickup hours must hold a whole number of {nameof(CanteenOptions.PickupWindowMinutes)}.")
    .ValidateOnStart();
builder.Services.AddSingleton<CanteenClock>();

builder.Services.AddInfrastructure(builder.Configuration);

// HTTPS outside Development (D69): the redirect, HSTS, forwarded headers only from configured proxies.
var requireHttps = HttpsSetup.RequiresHttps(builder.Configuration, builder.Environment);
builder.Services.AddCanteenHttps(builder.Configuration);

// Sign-in with an HTTP-only cookie and the password hasher (D42, ADR-042); a Secure cookie where HTTPS is required.
builder.Services.AddCanteenAuth(requireHttps);

// Email (D53): SMTP, or the pickup folder in Development (Email:Mode).
builder.Services.AddCanteenEmail();

// Card top-ups (D67): Stripe's test mode, or a fake provider in Development (Stripe:Mode).
builder.Services.AddCanteenPayments();

// Notifications (D70): the background service that sends the emails students chose and the reminder (R40, R42).
builder.Services.AddCanteenNotifications();

// One hand-written handler per use case, registered explicitly by interface (README §8.1, no mediator).
builder.Services.AddMenuItemsHandlers();
builder.Services.AddDailyMenusHandlers();
builder.Services.AddOrdersHandlers();
builder.Services.AddCartsHandlers();
builder.Services.AddWalletsHandlers();
builder.Services.AddNotificationsHandlers();
builder.Services.AddWaitlistsHandlers();
builder.Services.AddFavouritesHandlers();
builder.Services.AddSessionsHandlers();
builder.Services.AddAuditHandlers();
builder.Services.AddReportsHandlers();
builder.Services.AddCanteenHandlers();
builder.Services.AddForecastHandlers();
builder.Services.AddAccountsHandlers();
builder.Services.AddAuthHandlers();

var app = builder.Build();

// SQLite schema from the EF Core migrations, applied at startup (D23).
app.Services.MigrateDatabase();

// The staff accounts of Accounts:Seed (D42; only Development has any, SYNTHETIC, from .dev-accounts.json since D69).
await app.Services.SeedAccountsAsync();

// Before anything answers: the client's scheme behind a proxy, then HTTPS where it is required.
app.UseCanteenHttps(requireHttps);

// A request that cannot be bound (malformed JSON, "2026-13-45" as a date) is the client's fault: keep its 400
// instead of turning it into a 500.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();

// After status code pages, so a 401 or 403 from the cookie handler also gets its ProblemDetails and code (README §7).
app.UseAuthentication();
app.UseAuthorization();

// Every route is versioned (README §7, D17). A breaking change gets a new group, e.g. "/api/v2".
// Every route needs a signed-in account (D42): the few open ones say AllowAnonymous(), and a slice that belongs to one
// role adds its policy (Policies). On the group, not as a fallback policy, so an unknown route stays a 404.
var v1 = app.MapGroup("/api/v1").RequireAuthorization();
v1.MapMenuItemsEndpoints();
v1.MapDailyMenusEndpoints();
v1.MapOrdersEndpoints();
v1.MapCartsEndpoints();
v1.MapWalletsEndpoints();
v1.MapNotificationsEndpoints();
v1.MapWaitlistsEndpoints();
v1.MapFavouritesEndpoints();
v1.MapSessionsEndpoints();
v1.MapAuditEndpoints();
v1.MapReportsEndpoints();
v1.MapCanteenEndpoints();
v1.MapForecastEndpoints();
v1.MapForecastAccuracyEndpoint();
v1.MapForecastLogEndpoints();
v1.MapAccountsEndpoints();
v1.MapAuthEndpoints();

// Where email goes, in one line of the log (D55): the mode, and for SMTP the server and the user.
EmailSetup.LogEmailSettings(app.Services);

// And who takes card payments (D67), never a key.
PaymentSetup.LogPaymentSettings(app.Services);

// Development only, and only with email in the pickup folder: the last sign-up code sent to an address (D53).
if (app.Environment.IsDevelopment() && EmailSetup.UsesPickupFolder(app.Services))
{
    v1.MapDevMailEndpoints();
}

// Development only, and only with the fake provider: paying its checkout (D67).
if (app.Environment.IsDevelopment() && PaymentSetup.UsesFakeProvider(app.Services))
{
    v1.MapDevCheckoutEndpoints();
}

// The brief's own forecast route, kept as an alias of /api/v1/menu/forecast (D17), with the same policy.
app.MapGroup("/api").RequireAuthorization().MapForecastEndpoints(GetDemandForecastEndpoint.BriefRouteName);

app.Run();
