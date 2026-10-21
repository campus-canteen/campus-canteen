using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public static class UpdateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPut("/{id:guid}", HandleAsync).WithName("UpdateDailyMenu");
    }

    private static async Task<IResult> HandleAsync(Guid id, UpdateDailyMenuRequest request, IDailyMenuRepository repository, CancellationToken cancellationToken)
    {
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing.IsFailure) return existing.Error.ToProblem();
        if (request.Entries is null || request.Slots is null || request.Entries.Count == 0 || request.Slots.Count == 0)
        {
            return TypedResults.Problem(detail: "A daily menu requires entries and slots.", statusCode: StatusCodes.Status400BadRequest);
        }

        var entries = request.Entries.Select(item => new DailyMenuEntry(Guid.NewGuid(), item.MenuItemId, item.PortionsTotal)).ToArray();
        var slotResults = request.Slots.Select(slot => (window: PickupWindow.Create(slot.Start, slot.End), slot)).ToArray();
        if (slotResults.Any(item => item.window.IsFailure))
        {
            return slotResults.First(item => item.window.IsFailure).window.Error.ToProblem();
        }

        var update = existing.Value.Update(entries, slotResults.Select(item => new PickupSlot(Guid.NewGuid(), item.window.Value, item.slot.Capacity)));
        if (update.IsFailure) return update.Error.ToProblem();
        var result = await repository.UpdateAsync(existing.Value, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(UpdateDailyMenuResponse.From(result.Value)) : result.Error.ToProblem();
    }
}
