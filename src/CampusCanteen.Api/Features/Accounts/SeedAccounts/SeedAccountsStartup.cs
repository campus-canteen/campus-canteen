using CampusCanteen.Api.Common.Cqrs;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Accounts.SeedAccounts;

public static class SeedAccountsStartup
{
    /// <summary>The command that writes this machine's development credentials (<c>.dev-accounts.json</c>, gitignored).</summary>
    public const string MissingCredentialsCommand = "dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts";

    /// <summary>
    /// Runs <see cref="SeedAccountsHandler"/> once at startup, after the migrations, on the <c>Accounts:Seed</c> entries.
    /// A refused entry is a configuration mistake: the API does not start, and the message names the entry's error. An
    /// entry without a password means the development credentials were never generated on this machine (D69, F8): the
    /// message says the one command that makes them.
    /// </summary>
    public static async Task SeedAccountsAsync(this IServiceProvider services)
    {
        var seed = services.GetRequiredService<IOptions<AccountSeedOptions>>().Value.Seed;
        if (seed.Count == 0)
        {
            return;
        }

        if (seed.FirstOrDefault(entry => string.IsNullOrEmpty(entry.Password)) is { } missing)
        {
            throw new InvalidOperationException(
                $"{AccountSeedOptions.SectionName}:Seed has no password for {missing.Email}: no development credentials on this machine. " +
                $"From the repository root, run once: {MissingCredentialsCommand} (README §17).");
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
