using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Domain.Tests.Notifications;

public class NotificationErrorsTests
{
    [Fact]
    public void Given_TheCodes_When_Read_Then_AreValidationErrors()
    {
        NotificationErrors.InvalidPage.Code.Should().Be("Notification.InvalidPage");
        NotificationErrors.ReadTargetRequired.Code.Should().Be("Notification.ReadTargetRequired");
        NotificationErrors.UnknownKind("x").Type.Should().Be(ErrorType.Validation);
    }
}
