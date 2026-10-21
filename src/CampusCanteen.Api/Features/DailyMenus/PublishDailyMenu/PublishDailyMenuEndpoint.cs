using CampusCanteen.Api.Common;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public static class PublishDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", HandleAsync).WithName("PublishDailyMenu");
    }

    private static async Task<IResult> HandleAsync(
        PublishDailyMenuRequest request,
        IDailyMenuRepository repository,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (request.Entries is null || request.Slots is null || request.Entries.Count == 0 || request.Slots.Count == 0)
        {
            return TypedResults.Problem(detail: "A daily menu requires entries and slots.", statusCode: StatusCodes.Status400BadRequest);
        }

        var entries = request.Entries.Select(item => new DailyMenuEntry(Guid.NewGuid(), item.MenuItemId, item.PortionsTotal)).ToArray();
        var slots = request.Slots.Select(slot =>
        {
            var window = PickupWindow.Create(slot.Start, slot.End);
            return (window, slot);
        }).ToArray();
        if (slots.Any(item => item.window.IsFailure))
        {
            return slots.First(item => item.window.IsFailure).window.Error.ToProblem();
        }

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var menu = DailyMenu.Create(
            Guid.NewGuid(),
            request.Date,
            entries,
            slots.Select(item => new PickupSlot(Guid.NewGuid(), item.window.Value, item.slot.Capacity)),
            today);
        if (menu.IsFailure) return menu.Error.ToProblem();
        var existing = await repository.GetByDateAsync(request.Date, cancellationToken);
        if (existing.IsSuccess) return Error.Conflict("DailyMenu.AlreadyPublished", "A daily menu already exists for this date.").ToProblem();
        var result = await repository.AddAsync(menu.Value, cancellationToken);
        if (result.IsFailure) return result.Error.ToProblem();
        return TypedResults.Created($"/api/v1/daily-menus/{result.Value.Id}", PublishDailyMenuResponse.From(result.Value));
    }
}
