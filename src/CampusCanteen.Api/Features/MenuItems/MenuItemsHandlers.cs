using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

namespace CampusCanteen.Api.Features.MenuItems;

public static class MenuItemsHandlers
{
    /// <summary>Registers every MenuItems handler by its interface. Explicit on purpose: no scanning, no mediator.</summary>
    public static IServiceCollection AddMenuItemsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateMenuItemCommand, CreateMenuItemResponse>, CreateMenuItemHandler>();
        services.AddScoped<IQueryHandler<GetMenuItemByIdQuery, GetMenuItemByIdResponse>, GetMenuItemByIdHandler>();
        services.AddScoped<IQueryHandler<GetMenuItemsQuery, GetMenuItemsResponse>, GetMenuItemsHandler>();
        services.AddScoped<ICommandHandler<UpdateMenuItemCommand, UpdateMenuItemResponse>, UpdateMenuItemHandler>();
        services.AddScoped<ICommandHandler<DeleteMenuItemCommand>, DeleteMenuItemHandler>();

        return services;
    }
}
