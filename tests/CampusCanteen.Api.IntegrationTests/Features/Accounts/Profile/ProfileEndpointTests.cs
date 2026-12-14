using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.UpdateMyProfile;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.Profile;

/// <summary>R36 (D68): every role reads and changes its own profile over HTTP; the database keeps what was saved.</summary>
public sealed class ProfileEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_ANewStudent_When_ReadingTheProfile_Then_Returns200WithNoLanguageAndNoAllergens()
    {
        var student = await _factory.CreateStudentAsync();

        var profile = await student.GetFromJsonAsync<ProfileResponse>(ApiClientExtensions.MyProfile);

        profile!.Role.Should().Be("Student");
        profile.Language.Should().BeNull();
        profile.HiddenAllergens.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_AStudent_When_ChangingEveryField_Then_Returns200AndStoresThem()
    {
        var student = await _factory.CreateStudentAsync();
        var id = await student.AccountIdAsync();

        var response = await student.PutAsJsonAsync(
            ApiClientExtensions.MyProfile, new UpdateMyProfileRequest(" Ana Maria ", "RO", ["Milk", "nuts"]));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ProfileResponse>();
        body!.Name.Should().Be("Ana Maria");
        body.Language.Should().Be("ro");
        body.HiddenAllergens.Should().Equal("Milk", "Nuts");
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == id));
        stored.PreferredLanguage.Should().Be("ro");
        stored.HiddenAllergens.Should().Be(Allergens.Milk | Allergens.Nuts);
        (await student.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me))!.Name.Should().Be("Ana Maria");
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_OnlyALanguage_When_Changing_Then_KeepsTheNameAndTheAllergens()
    {
        var student = await _factory.CreateStudentAsync();
        await student.PutAsJsonAsync(ApiClientExtensions.MyProfile, new UpdateMyProfileRequest("Ana", null, ["Fish"]));

        var response = await student.PutAsJsonAsync(ApiClientExtensions.MyProfile, new { language = "fr" });

        var body = await response.Content.ReadFromJsonAsync<ProfileResponse>();
        body!.Name.Should().Be("Ana");
        body.Language.Should().Be("fr");
        body.HiddenAllergens.Should().Equal("Fish");
    }

    [Theory]
    [Trait("Rule", "R36")]
    [InlineData("{\"name\":\"  \"}", "Account.NameRequired")]
    [InlineData("{\"language\":\"de\"}", "Account.LanguageInvalid")]
    [InlineData("{\"hiddenAllergens\":[\"Chocolate\"]}", "MenuItem.UnknownAllergen")]
    public async Task Given_ABadField_When_Changing_Then_Returns400WithItsCodeAndStoresNothing(string json, string code)
    {
        var student = await _factory.CreateStudentAsync();
        var id = await student.AccountIdAsync();

        var response = await student.PutAsync(ApiClientExtensions.MyProfile, new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(code);
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == id));
        stored.PreferredLanguage.Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_AManagerHidingAllergens_When_Changing_Then_Returns400AllergensStudentsOnly()
    {
        var manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

        var response = await manager.PutAsJsonAsync(ApiClientExtensions.MyProfile, new UpdateMyProfileRequest(null, null, ["Milk"]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.AllergensStudentsOnly");
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_AnAdministrator_When_ChangingNameAndLanguage_Then_Returns200()
    {
        var admin = await _factory.CreateClientAsAsync(AccountRole.Administrator);

        var response = await admin.PutAsJsonAsync(ApiClientExtensions.MyProfile, new UpdateMyProfileRequest("Admin", "ro", null));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<ProfileResponse>())!.Role.Should().Be("Administrator");
    }

    public void Dispose() => _factory.Dispose();
}
