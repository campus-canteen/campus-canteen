using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

/// <summary>
/// The canteen's cutoff and "today" from <see cref="CanteenClock"/> (configuration + <see cref="TimeProvider"/>), and the
/// default pickup windows from <see cref="CanteenOptions"/>, so a client never hardcodes 10:00, 12:00–15:00 or 20 orders,
/// and never trusts its own clock (D3, D31). Reads nothing stored and never fails.
/// </summary>
public sealed class GetCanteenSettingsHandler(CanteenClock clock, IOptions<CanteenOptions> options)
    : IQueryHandler<GetCanteenSettingsQuery, GetCanteenSettingsResponse>
{
    public Task<Result<GetCanteenSettingsResponse>> HandleAsync(GetCanteenSettingsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Result<GetCanteenSettingsResponse> settings = GetCanteenSettingsResponse.From(clock, options.Value);
        return Task.FromResult(settings);
    }
}
