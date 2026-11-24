using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Api.Features.Accounts.GetStaffAccounts;
using CampusCanteen.Api.Features.Accounts.RegisterStudent;
using CampusCanteen.Api.Features.Accounts.SeedAccounts;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;

namespace CampusCanteen.Api.Features.Accounts;

public static class AccountsHandlers
{
    /// <summary>Registers every Accounts handler by its interface, and the seed's settings. Explicit on purpose: no scanning.</summary>
    public static IServiceCollection AddAccountsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<RegisterStudentCommand, AccountResponse>, RegisterStudentHandler>();
        services.AddScoped<ICommandHandler<SeedAccountsCommand, int>, SeedAccountsHandler>();
        services.AddScoped<IQueryHandler<GetStaffAccountsQuery, IReadOnlyList<StaffAccountResponse>>, GetStaffAccountsHandler>();
        services.AddScoped<ICommandHandler<CreateStaffAccountCommand, StaffAccountResponse>, CreateStaffAccountHandler>();
        services.AddScoped<ICommandHandler<UpdateStaffAccountCommand, StaffAccountResponse>, UpdateStaffAccountHandler>();
        services.AddOptions<AccountSeedOptions>().BindConfiguration(AccountSeedOptions.SectionName);

        return services;
    }
}
