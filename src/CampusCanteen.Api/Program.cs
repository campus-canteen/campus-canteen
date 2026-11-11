using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Canteen;
using CampusCanteen.Api.Features.DailyMenus;
using CampusCanteen.Api.Features.Forecast;
using CampusCanteen.Api.Features.Forecast.GetDemandForecast;
using CampusCanteen.Api.Features.MenuItems;
using CampusCanteen.Api.Features.Orders;
using CampusCanteen.Api.Features.Reports;
using CampusCanteen.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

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

// One hand-written handler per use case, registered explicitly by interface (README §8.1, no mediator).
builder.Services.AddMenuItemsHandlers();
builder.Services.AddDailyMenusHandlers();
builder.Services.AddOrdersHandlers();
builder.Services.AddReportsHandlers();
builder.Services.AddCanteenHandlers();
builder.Services.AddForecastHandlers();

var app = builder.Build();

// SQLite schema from the EF Core model (D23: EnsureCreated this sprint, migrations later).
app.Services.EnsureDatabaseCreated();

// A request that cannot be bound (malformed JSON, "2026-13-45" as a date) is the client's fault: keep its 400
// instead of turning it into a 500.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();

// Every route is versioned (README §7, D17). A breaking change gets a new group, e.g. "/api/v2".
var v1 = app.MapGroup("/api/v1");
v1.MapMenuItemsEndpoints();
v1.MapDailyMenusEndpoints();
v1.MapOrdersEndpoints();
v1.MapReportsEndpoints();
v1.MapCanteenEndpoints();
v1.MapForecastEndpoints();

// The brief's own forecast route, kept as an alias of /api/v1/menu/forecast (D17).
app.MapGroup("/api").MapForecastEndpoints(GetDemandForecastEndpoint.BriefRouteName);

app.Run();
