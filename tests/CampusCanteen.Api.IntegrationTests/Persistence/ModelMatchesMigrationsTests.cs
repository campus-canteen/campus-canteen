using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// The model-drift guard (step F5): the <see cref="CampusCanteenDbContext"/> the API builds must match its migrations.
/// A refactor of an entity EF Core maps (a constructor, a property) could change the model without anyone running
/// <c>dotnet ef</c>, which only M1 runs (D23); this test fails first.
/// </summary>
public sealed class ModelMatchesMigrationsTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();

    [Fact]
    public void Given_TheModel_When_ComparedWithTheMigrations_Then_NothingIsPending()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();

        var pending = context.Database.HasPendingModelChanges();

        pending.Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}
