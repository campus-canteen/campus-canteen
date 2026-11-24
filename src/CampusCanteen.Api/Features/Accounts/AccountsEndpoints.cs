using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Api.Features.Accounts.GetStaffAccounts;
using CampusCanteen.Api.Features.Accounts.RegisterStudent;
using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;

namespace CampusCanteen.Api.Features.Accounts;

public static class AccountsEndpoints
{
    /// <summary>Route group for the Accounts resource (under the API version group).</summary>
    public static IEndpointRouteBuilder MapAccountsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/accounts").WithTags("Accounts");

        RegisterStudentEndpoint.Map(group);

        // The administrator's staff accounts (R18).
        GetStaffAccountsEndpoint.Map(group);
        CreateStaffAccountEndpoint.Map(group);
        UpdateStaffAccountEndpoint.Map(group);

        return app;
    }
}
