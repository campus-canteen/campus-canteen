using CampusCanteen.Api.Features.Accounts.UpdateMyProfile;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Tests.Features.Accounts.UpdateMyProfile;

[Trait("Rule", "R40")]
public class UpdateMyProfileEmailNotificationsTests
{
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly Account _manager = AccountBuilder.With("manager@canteen.example", AccountRole.Manager);
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Given_KindsByName_When_Updating_Then_StoresThemAndAnswersThemInTheListOrder()
    {
        var result = await Handler().HandleAsync(Command(_student, ["noShowRecorded", " DishBack "]), CancellationToken.None);

        result.Value.EmailNotifications.Should().Equal("DishBack", "NoShowRecorded");
        _student.EmailNotifications.Should().Be(NotificationKind.DishBack | NotificationKind.NoShowRecorded);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AnEmptyList_When_Updating_Then_WantsNoEmail()
    {
        _student.ChangeProfile(new ProfileChange(null, null, null, NotificationKind.TopUpCredited));

        await Handler().HandleAsync(Command(_student, []), CancellationToken.None);

        _student.EmailNotifications.Should().Be(NotificationKind.None);
    }

    [Fact]
    public async Task Given_AnUnknownKind_When_Updating_Then_ReturnsUnknownKindAndSavesNothing()
    {
        var result = await Handler().HandleAsync(Command(_student, ["Newsletter"]), CancellationToken.None);

        result.Error.Code.Should().Be("Notification.UnknownKind");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownAllergenAndAnUnknownKind_When_Updating_Then_TheAllergenIsReportedFirst()
    {
        var command = new UpdateMyProfileCommand(_student.Id, null, null, ["Chocolate"]) { EmailNotifications = ["Newsletter"] };

        var result = await Handler().HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.UnknownAllergen");
    }

    [Fact]
    public async Task Given_Staff_When_ChoosingAKind_Then_ReturnsStudentsOnly()
    {
        var result = await Handler().HandleAsync(Command(_manager, ["DishBack"]), CancellationToken.None);

        result.Error.Code.Should().Be("Account.EmailNotificationsStudentsOnly");
    }

    private static UpdateMyProfileCommand Command(Account account, IReadOnlyList<string?> kinds) =>
        new(account.Id, null, null, null) { EmailNotifications = kinds };

    private UpdateMyProfileHandler Handler() => new(new FakeAccountRepository(_student, _manager), _unitOfWork);

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_NoEmailChoices_When_UpdatingTheName_Then_KeepsTheChoicesMade()
    {
        _student.ChangeProfile(new ProfileChange(null, null, null, NotificationKind.DishBack));

        await Handler().HandleAsync(new UpdateMyProfileCommand(_student.Id, "Ana Maria", null, null), CancellationToken.None);

        _student.EmailNotifications.Should().Be(NotificationKind.DishBack);
    }
}
