using CampusCanteen.Api.Features.Accounts.RegisterStudent;

namespace CampusCanteen.Api.Features.Accounts;

public static class AccountsEndpoints
{
    /// <summary>Route group for the Accounts resource (under the API version group).</summary>
    public static IEndpointRouteBuilder MapAccountsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/accounts").WithTags("Accounts");

        RegisterStudentEndpoint.Map(group);

        return app;
    }
}
