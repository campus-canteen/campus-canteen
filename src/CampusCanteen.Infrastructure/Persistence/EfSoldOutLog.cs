using CampusCanteen.Domain.DailyMenus;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CampusCanteen.Infrastructure.Persistence;

/// <summary>
/// Records a sold-out refusal (R19, D47) in its <b>own</b> <see cref="CampusCanteenDbContext"/> scope and save, as
/// <see cref="EfForecastLog"/> does: the request's unit of work holds the menu the refusal came from, and nothing of it
/// may be saved. The first refusal of a student, dish and date is kept; a later one is skipped, and one that loses a race
/// to a parallel request fails on the key and is only a warning. A failed write never changes the student's answer.
/// </summary>
public sealed partial class EfSoldOutLog(IServiceScopeFactory scopes, ILogger<EfSoldOutLog> logger) : ISoldOutLog
{
    public async Task RecordAsync(SoldOutRefusal refusal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(refusal);

        try
        {
            using var scope = scopes.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
            var recorded = await context.SoldOutRefusals.AnyAsync(
                row => row.MenuDate == refusal.MenuDate && row.MenuItemId == refusal.MenuItemId && row.StudentId == refusal.StudentId,
                cancellationToken);
            if (recorded)
            {
                return;
            }

            context.Add(refusal);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            LogWriteFailed(logger, exception, refusal.MenuItemId, refusal.MenuDate);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The sold-out refusal of dish {MenuItemId} on {MenuDate} could not be written; the refusal was still returned.")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception, Guid menuItemId, DateOnly menuDate);
}
