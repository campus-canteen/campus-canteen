using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Domain.DailyMenus;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

/// <summary><c>POST /api/v1/daily-menus</c>: issue #12, rule R9 (README §7).</summary>
public static class PublishDailyMenuEndpoint
{
    public const string Name = "PublishDailyMenu";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync).WithName(Name);

    private static async Task<Results<CreatedAtRoute<PublishDailyMenuResponse>, ProblemHttpResult>> HandleAsync(
        PublishDailyMenuRequest request,
        IDailyMenuRepository repository,
        CanteenClock clock,
        CancellationToken cancellationToken)
    {
        var menu = DailyMenu.Publish(
            request.Date,
            (request.Entries ?? []).Select(entry => entry.ToDomain()),
            (request.Slots ?? []).Select(slot => slot.ToDomain()),
            clock.Today);
        if (menu.IsFailure)
        {
            return menu.Error.ToProblem();
        }

        // The repository refuses a second menu for the same date (DailyMenu.AlreadyPublished).
        var added = await repository.AddAsync(menu.Value, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error.ToProblem();
        }

        return TypedResults.CreatedAtRoute(
            PublishDailyMenuResponse.From(added.Value),
            GetDailyMenuByIdEndpoint.Name,
            new { id = added.Value.Id });
    }
}
