using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

namespace CampusCanteen.Api.Features.DailyMenus;

public static class DailyMenusHandlers
{
    /// <summary>Registers every DailyMenus handler by its interface. Explicit on purpose: no scanning, no mediator.</summary>
    public static IServiceCollection AddDailyMenusHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<PublishDailyMenuCommand, PublishDailyMenuResponse>, PublishDailyMenuHandler>();
        services.AddScoped<IQueryHandler<GetDailyMenuByIdQuery, GetDailyMenuByIdResponse>, GetDailyMenuByIdHandler>();
        services.AddScoped<IQueryHandler<GetDailyMenusQuery, GetDailyMenusResponse>, GetDailyMenusHandler>();
        services.AddScoped<IQueryHandler<GetDailyMenuQuery, GetDailyMenuResponse>, GetDailyMenuHandler>();
        services.AddScoped<ICommandHandler<UpdateDailyMenuCommand, UpdateDailyMenuResponse>, UpdateDailyMenuHandler>();
        services.AddScoped<ICommandHandler<DeleteDailyMenuCommand>, DeleteDailyMenuHandler>();

        return services;
    }
}
