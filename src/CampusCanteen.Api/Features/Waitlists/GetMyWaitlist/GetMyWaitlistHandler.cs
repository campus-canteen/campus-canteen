using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;

/// <summary>D70: the dishes the signed-in student waits for on a day, so the menu shows which are asked for. Never 404.</summary>
public sealed class GetMyWaitlistHandler(IWaitlistRepository waitlists) : IQueryHandler<GetMyWaitlistQuery, GetMyWaitlistResponse>
{
    public async Task<Result<GetMyWaitlistResponse>> HandleAsync(GetMyWaitlistQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.MenuDate == default)
        {
            return WaitlistErrors.MenuDateRequired;
        }

        var dishes = await waitlists.GetDishesAsync(query.StudentId, query.MenuDate, cancellationToken);
        return new GetMyWaitlistResponse(query.MenuDate, dishes);
    }
}
