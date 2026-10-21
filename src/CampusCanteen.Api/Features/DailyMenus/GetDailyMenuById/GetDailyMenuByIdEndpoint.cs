using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public static class GetDailyMenuByIdEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", HandleAsync).WithName("GetDailyMenuById");
    }

    private static async Task<IResult> HandleAsync(Guid id, IDailyMenuRepository repository, CancellationToken cancellationToken)
    {
        var result = await repository.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(DailyMenuResponse.From(result.Value)) : result.Error.ToProblem();
    }
}
