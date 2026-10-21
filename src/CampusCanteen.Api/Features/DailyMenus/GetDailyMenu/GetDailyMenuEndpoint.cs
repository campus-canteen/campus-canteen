using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;

public static class GetDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/by-date/{date}", HandleAsync).WithName("GetDailyMenu");
    }

    private static async Task<IResult> HandleAsync(DateOnly date, IDailyMenuRepository repository, CancellationToken cancellationToken)
    {
        var result = await repository.GetByDateAsync(date, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(DailyMenuResponse.From(result.Value)) : result.Error.ToProblem();
    }
}
