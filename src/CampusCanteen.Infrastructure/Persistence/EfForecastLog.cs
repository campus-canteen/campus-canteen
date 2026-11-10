using CampusCanteen.Forecasting;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CampusCanteen.Infrastructure.Persistence;

/// <summary>
/// Writes the forecast log (D37) in its <b>own</b> <see cref="CampusCanteenDbContext"/> scope and save: it is telemetry,
/// so it never goes through the request's unit of work, and <c>GetDemandForecast</c> stays a read-only query for menus,
/// stock and orders (R10). A failed write is a warning in the log, never a failed forecast.
/// </summary>
public sealed partial class EfForecastLog(IServiceScopeFactory scopes, ILogger<EfForecastLog> logger) : IForecastLog
{
    public async Task WriteAsync(ForecastLogEntry entry, CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
            context.Add(entry);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            LogWriteFailed(logger, exception, entry.Id);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The forecast log row {Id} could not be written; the forecast was still returned.")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception, Guid id);
}
