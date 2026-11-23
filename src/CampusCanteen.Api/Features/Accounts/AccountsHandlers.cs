using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.RegisterStudent;
using CampusCanteen.Api.Features.Accounts.SeedAccounts;
using CampusCanteen.Api.Features.Accounts.Shared;

namespace CampusCanteen.Api.Features.Accounts;

public static class AccountsHandlers
{
    /// <summary>Registers every Accounts handler by its interface, and the seed's settings. Explicit on purpose: no scanning.</summary>
    public static IServiceCollection AddAccountsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<RegisterStudentCommand, AccountResponse>, RegisterStudentHandler>();
        services.AddScoped<ICommandHandler<SeedAccountsCommand, int>, SeedAccountsHandler>();
        services.AddOptions<AccountSeedOptions>().BindConfiguration(AccountSeedOptions.SectionName);

        return services;
    }
}
