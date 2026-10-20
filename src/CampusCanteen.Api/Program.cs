using CampusCanteen.Api.Features.DailyMenus;
using CampusCanteen.Api.Features.MenuItems;
using CampusCanteen.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Unhandled exceptions and empty error responses (e.g. an unknown route) also come back as ProblemDetails.
builder.Services.AddProblemDetails();

// Every clock-dependent rule reads the time from here, never from DateTime (README §5).
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddInfrastructure();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapMenuItemsEndpoints();
app.MapDailyMenusEndpoints();

app.Run();
