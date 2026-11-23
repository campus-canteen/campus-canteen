using CampusCanteen.Api.Features.Accounts.RegisterStudent;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.RegisterStudent;

public sealed class RegisterStudentEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public RegisterStudentEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_ValidDetails_When_Registering_Then_Returns201AndStoresAStudentWithAHashedPassword()
    {
        var request = new RegisterStudentRequest(" Ana@Student.Example ", " Ana Pop ", "correct-horse");

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Register, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<AccountResponse>();
        body.Should().BeEquivalentTo(new { Email = "ana@student.example", Name = "Ana Pop", Role = "Student" });
        (await response.Content.ReadAsStringAsync()).Should().NotContainEquivalentOf("password");
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync());
        stored.Id.Should().Be(body!.Id);
        stored.Role.Should().Be(AccountRole.Student);
        stored.PasswordHash.Should().NotContain("correct-horse").And.HaveLength(84, "Identity's v3 format: 1 + 4 + 4 + 4 + 16 + 32 bytes in base64");
    }

    [Fact]
    public async Task Given_ValidDetails_When_Registering_Then_DoesNotSignIn()
    {
        await _client.RegisterStudentAsync("ana@student.example");

        var me = await _client.GetAsync(ApiClientExtensions.Me);

        me.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_EmailTakenInOtherCase_When_Registering_Then_Returns409EmailTakenAndStoresNothing()
    {
        await _client.RegisterStudentAsync("ana@student.example");

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Register, new RegisterStudentRequest("ANA@student.example", "Ana", "another-password"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailTaken");
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(1);
    }

    [Theory]
    [InlineData("ana@student.example", "Ana", "short", "Account.PasswordTooShort")]
    [InlineData("not-an-email", "Ana", "correct-horse", "Account.EmailInvalid")]
    [InlineData("", "Ana", "correct-horse", "Account.EmailRequired")]
    [InlineData("ana@student.example", "", "correct-horse", "Account.NameRequired")]
    public async Task Given_InvalidDetails_When_Registering_Then_Returns400WithTheCodeAndStoresNothing(string email, string name, string password, string code)
    {
        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Register, new RegisterStudentRequest(email, name, password));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(code);
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
