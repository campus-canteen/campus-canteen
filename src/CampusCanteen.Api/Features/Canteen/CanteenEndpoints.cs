using CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

namespace CampusCanteen.Api.Features.Canteen;

public static class CanteenEndpoints
{
    /// <summary>Route group for the canteen's own settings (under the API version group). Each slice maps its own route.</summary>
    public static IEndpointRouteBuilder MapCanteenEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/canteen").WithTags("Canteen");

        GetCanteenSettingsEndpoint.Map(group);

        return app;
    }
}
