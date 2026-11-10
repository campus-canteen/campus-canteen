using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

namespace CampusCanteen.Api.Features.Canteen;

public static class CanteenHandlers
{
    /// <summary>Registers every Canteen handler by its interface. Explicit on purpose: no scanning, no mediator.</summary>
    public static IServiceCollection AddCanteenHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetCanteenSettingsQuery, GetCanteenSettingsResponse>, GetCanteenSettingsHandler>();
        return services;
    }
}
