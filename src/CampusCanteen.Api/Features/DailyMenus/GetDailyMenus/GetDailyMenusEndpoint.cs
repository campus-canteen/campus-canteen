using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public static class GetDailyMenusEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", HandleAsync).WithName("GetDailyMenus");
    }

    private static async Task<IResult> HandleAsync(DateOnly? from, DateOnly? to, IDailyMenuRepository repository, CancellationToken cancellationToken)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return TypedResults.Problem(detail: "The from date must not be after the to date.", statusCode: StatusCodes.Status400BadRequest);
        }

        var menus = await repository.GetAllAsync(from, to, cancellationToken);
        return TypedResults.Ok(menus.Select(DailyMenuResponse.From).ToArray());
    }
}
