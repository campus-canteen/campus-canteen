using CampusCanteen.Api.Features.Accounts.GetMyProfile;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.Accounts.GetMyProfile;

public class GetMyProfileHandlerTests
{
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_AStudentWithAProfile_When_Reading_Then_ReturnsTheLanguageAndTheAllergensByName()
    {
        _student.ChangeProfile(new ProfileChange(null, "ro", Allergens.Nuts | Allergens.Gluten));
        var handler = new GetMyProfileHandler(new FakeAccountRepository(_student));

        var result = await handler.HandleAsync(new GetMyProfileQuery(_student.Id), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new
        {
            _student.Id,
            Email = "ana@info.uaic.ro",
            Name = "Ana Pop",
            Role = "Student",
            Language = "ro",
        });
        result.Value.HiddenAllergens.Should().Equal("Gluten", "Nuts");
    }

    [Fact]
    public async Task Given_AnAccountGoneSinceTheSessionCheck_When_Reading_Then_ReturnsNotFound()
    {
        var handler = new GetMyProfileHandler(new FakeAccountRepository());

        var result = await handler.HandleAsync(new GetMyProfileQuery(_student.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }
}
