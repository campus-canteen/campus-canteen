using CampusCanteen.Api.Features.Accounts.UpdateMyProfile;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.Accounts.UpdateMyProfile;

public class UpdateMyProfileHandlerTests
{
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly Account _manager = AccountBuilder.With("manager@canteen.example", AccountRole.Manager);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAccountRepository _accounts;

    public UpdateMyProfileHandlerTests() => _accounts = new(_student, _manager);

    private UpdateMyProfileHandler Handler => new(_accounts, _unitOfWork);

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_EveryField_When_Updating_Then_ChangesThemAndSavesOnce()
    {
        var result = await Handler.HandleAsync(
            new UpdateMyProfileCommand(_student.Id, "Ana Maria", "fr", ["milk", " Eggs "]), CancellationToken.None);

        result.Value.Name.Should().Be("Ana Maria");
        result.Value.Language.Should().Be("fr");
        result.Value.HiddenAllergens.Should().Equal("Eggs", "Milk");
        _student.HiddenAllergens.Should().Be(Allergens.Eggs | Allergens.Milk);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_OnlyTheLanguage_When_Updating_Then_KeepsTheRest()
    {
        _student.ChangeProfile(new ProfileChange(null, null, Allergens.Fish));

        var result = await Handler.HandleAsync(new UpdateMyProfileCommand(_student.Id, null, "ro", null), CancellationToken.None);

        result.Value.Name.Should().Be("Ana Pop");
        result.Value.Language.Should().Be("ro");
        result.Value.HiddenAllergens.Should().Equal("Fish");
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_AnEmptyList_When_Updating_Then_HidesNone()
    {
        _student.ChangeProfile(new ProfileChange(null, null, Allergens.Fish));

        var result = await Handler.HandleAsync(new UpdateMyProfileCommand(_student.Id, null, null, []), CancellationToken.None);

        result.Value.HiddenAllergens.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_AnUnknownAllergenAndAnUnknownAccount_When_Updating_Then_ReturnsUnknownAllergenFirst()
    {
        var result = await Handler.HandleAsync(
            new UpdateMyProfileCommand(Guid.CreateVersion7(), null, null, ["Chocolate"]), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.UnknownAllergen");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_AManagerHidingAllergens_When_Updating_Then_ReturnsAllergensStudentsOnlyAndSavesNothing()
    {
        var result = await Handler.HandleAsync(
            new UpdateMyProfileCommand(_manager.Id, "Mara", null, ["Milk"]), CancellationToken.None);

        result.Error.Code.Should().Be("Account.AllergensStudentsOnly");
        _manager.Name.Should().Be("Ana Pop");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R36")]
    public async Task Given_AManagerSendingNoAllergens_When_Updating_Then_ChangesTheName()
    {
        var result = await Handler.HandleAsync(new UpdateMyProfileCommand(_manager.Id, "Mara", "ro", []), CancellationToken.None);

        result.Value.Name.Should().Be("Mara");
        result.Value.Role.Should().Be("Manager");
        result.Value.HiddenAllergens.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AnAccountGoneSinceTheSessionCheck_When_Updating_Then_ReturnsNotFound()
    {
        var result = await Handler.HandleAsync(new UpdateMyProfileCommand(Guid.CreateVersion7(), "Ana", null, null), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }

    [Fact]
    public async Task Given_TheAccountDeletedBeforeTheUpdate_When_Updating_Then_ReturnsTheStoresErrorAndSavesNothing()
    {
        _accounts.NextUpdateError = AccountErrors.NotFound(_student.Id);

        var result = await Handler.HandleAsync(new UpdateMyProfileCommand(_student.Id, "Ana", null, null), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveFails_When_Updating_Then_ReturnsItsError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new UpdateMyProfileCommand(_student.Id, "Ana", null, null), CancellationToken.None);

        result.Error.Should().Be(ConcurrencyErrors.Conflict);
    }
}
