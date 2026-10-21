using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

/// <summary>
/// <c>PUT /api/v1/daily-menus/{id}</c>: issue #15 (README §7). The cutoff lock of R14 arrives with Sprint 2 handlers;
/// "not below what is already ordered" is already enforced by the aggregate.
/// </summary>
public static class UpdateDailyMenuEndpoint
{
    public const string Name = "UpdateDailyMenu";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<UpdateDailyMenuResponse>, ProblemHttpResult>> HandleAsync(
        Guid id,
        UpdateDailyMenuRequest request,
        IDailyMenuRepository repository,
        CancellationToken cancellationToken)
    {
        var menu = await repository.GetByIdAsync(id, cancellationToken);
        if (menu.IsFailure)
        {
            return menu.Error.ToProblem();
        }

        var updated = menu.Value.Update(
            (request.Entries ?? []).Select(entry => entry.ToDomain()),
            (request.Slots ?? []).Select(slot => slot.ToDomain()));
        if (updated.IsFailure)
        {
            return updated.Error.ToProblem();
        }

        var saved = await repository.UpdateAsync(menu.Value, cancellationToken);

        return saved.IsSuccess
            ? TypedResults.Ok(UpdateDailyMenuResponse.From(saved.Value))
            : saved.Error.ToProblem();
    }
}
