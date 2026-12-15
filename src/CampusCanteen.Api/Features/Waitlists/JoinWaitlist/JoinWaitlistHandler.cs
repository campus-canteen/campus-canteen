using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Features.Waitlists.JoinWaitlist;

/// <summary>
/// D70: the signed-in student waits for a sold-out dish of a day whose orders are open (R1). Nothing is held: when
/// portions come back the student is told, and the first to order gets them. Joining a list the student is already on
/// changes nothing; each join removes the student's entries for past days (as carts, D60). A lost race on the unique
/// index (two joins at once) is retried once and then finds the entry.
/// </summary>
public sealed class JoinWaitlistHandler(
    IWaitlistRepository waitlists,
    IDailyMenuRepository dailyMenus,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<JoinWaitlistCommand>
{
    public async Task<Result> HandleAsync(JoinWaitlistCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = WaitlistEntry.CanJoin(command.StudentId, command.MenuDate, command.MenuItemId);
        if (valid.IsFailure)
        {
            return valid;
        }

        var result = await TryJoinAsync(command, cancellationToken);
        if (result.IsSuccess || result.Error.Code != ConcurrencyErrors.Conflict.Code)
        {
            return result;
        }

        unitOfWork.Reset();
        return await TryJoinAsync(command, cancellationToken);
    }

    private async Task<Result> TryJoinAsync(JoinWaitlistCommand command, CancellationToken cancellationToken)
    {
        var soldOut = await CheckSoldOutAsync(command, cancellationToken);
        if (soldOut.IsFailure)
        {
            return soldOut;
        }

        if (await waitlists.ExistsAsync(command.StudentId, command.MenuDate, command.MenuItemId, cancellationToken))
        {
            return Result.Success();
        }

        await waitlists.RemoveBeforeAsync(command.StudentId, clock.Today, cancellationToken);

        // CanJoin accepted these same values, so Join cannot fail.
        var entry = WaitlistEntry.Join(command.StudentId, command.MenuDate, command.MenuItemId, clock.UtcNow).Value;
        await waitlists.AddAsync(entry, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The day's orders are open (R1), its menu has the dish, and the dish has no portion left.</summary>
    private async Task<Result> CheckSoldOutAsync(JoinWaitlistCommand command, CancellationToken cancellationToken)
    {
        if (clock.IsPastCutoff(command.MenuDate))
        {
            return OrderErrors.OrdersClosed;
        }

        var menu = await dailyMenus.GetByDateAsync(command.MenuDate, cancellationToken);
        if (menu.IsFailure)
        {
            return menu.Error;
        }

        var entry = menu.Value.Entries.FirstOrDefault(e => e.MenuItemId == command.MenuItemId);
        if (entry is null)
        {
            return DailyMenuErrors.ItemNotOnMenu(command.MenuItemId);
        }

        return entry.PortionsLeft > 0 ? WaitlistErrors.NotSoldOut : Result.Success();
    }
}
