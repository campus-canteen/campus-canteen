namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

public sealed record DeleteDailyMenuCommand(Guid Id)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
