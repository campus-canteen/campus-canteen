using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

/// <summary>
/// The canteen's cutoff and "today" from <see cref="CanteenClock"/> (configuration + <see cref="TimeProvider"/>), so a
/// client never hardcodes 10:00 or trusts its own clock (D31). Reads nothing stored and never fails.
/// </summary>
public sealed class GetCanteenSettingsHandler(CanteenClock clock)
    : IQueryHandler<GetCanteenSettingsQuery, GetCanteenSettingsResponse>
{
    public Task<Result<GetCanteenSettingsResponse>> HandleAsync(GetCanteenSettingsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Result<GetCanteenSettingsResponse> settings = GetCanteenSettingsResponse.From(clock);
        return Task.FromResult(settings);
    }
}
