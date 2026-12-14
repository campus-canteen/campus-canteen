using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary><see cref="EfStudentAccountsReader"/> on its own (D68): students only, the search, the order and the paging.</summary>
public sealed class EfStudentAccountsReaderTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();

    [Fact]
    public async Task Given_ThreeStudents_When_ReadingPageTwoOfTwo_Then_ReturnsTheThirdByNameAndCountsAll()
    {
        await _factory.AddAccountAsync("c@info.uaic.ro", AccountRole.Student);
        await _factory.AddAccountAsync("a@info.uaic.ro", AccountRole.Student);
        await _factory.AddAccountAsync("b@info.uaic.ro", AccountRole.Student);
        await _factory.AddAccountAsync("admin@canteen.example", AccountRole.Administrator);

        var page = await _factory.InDatabaseAsync(db => new EfStudentAccountsReader(db).GetAsync(null, 2, 2));

        page.TotalCount.Should().Be(3);
        page.Students.Should().ContainSingle().Which.Email.Should().Be("c@info.uaic.ro");
    }

    [Theory]
    [InlineData("  B@INFO ", 1)]
    [InlineData("Student (SYN", 1)]
    [InlineData("50%", 1)]
    [InlineData("a\\b", 0)]
    [InlineData("   ", 2)]
    public async Task Given_ASearch_When_Reading_Then_MatchesNameOrEmailIgnoringCase(string search, int count)
    {
        await _factory.AddAccountAsync("a@info.uaic.ro", AccountRole.Student);
        await _factory.AddAccountAsync("b@info.uaic.ro", AccountRole.Student);
        await _factory.InDatabaseAsync(async db =>
        {
            var account = await db.Accounts.SingleAsync(a => a.Email == "a@info.uaic.ro");
            account.ChangeProfile(new ProfileChange("Ana 50% off", null, null));
            return await db.SaveChangesAsync();
        });

        var page = await _factory.InDatabaseAsync(db => new EfStudentAccountsReader(db).GetAsync(search, 0, 20));

        page.TotalCount.Should().Be(count);
    }

    public void Dispose() => _factory.Dispose();
}
