using CampusCanteen.Api.Common.Cqrs;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Accounts.SeedAccounts;

public static class SeedAccountsStartup
{
    /// <summary>
    /// Runs <see cref="SeedAccountsHandler"/> once at startup, after the migrations, on the <c>Accounts:Seed</c> entries.
    /// A refused entry is a configuration mistake: the API does not start, and the message names the entry's error.
    /// </summary>
    public static async Task SeedAccountsAsync(this IServiceProvider services)
    {
        var seed = services.GetRequiredService<IOptions<AccountSeedOptions>>().Value.Seed;
        if (seed.Count == 0)
        {
            return;
        }

        using var scope = services.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<SeedAccountsCommand, int>>();
        var result = await handler.HandleAsync(new SeedAccountsCommand(seed), CancellationToken.None);
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"{AccountSeedOptions.SectionName}:Seed was refused: {result.Error.Code}, {result.Error.Message}");
        }
    }
}
