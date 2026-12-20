using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public sealed record PublishDailyMenuCommand(
    DateOnly Date,
    IReadOnlyList<NewMenuEntry> Entries,
    IReadOnlyList<NewPickupSlot> Slots)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
