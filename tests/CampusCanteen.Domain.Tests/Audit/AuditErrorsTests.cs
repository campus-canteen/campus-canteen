using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Domain.Tests.Audit;

public class AuditErrorsTests
{
    [Fact]
    [Trait("Rule", "R45")]
    public void Given_ABadPeriod_When_Refused_Then_IsAValidationErrorNamingTheLongestPeriod()
    {
        var error = AuditErrors.InvalidPeriod;

        error.Code.Should().Be("Audit.InvalidPeriod");
        error.Type.Should().Be(ErrorType.Validation);
        error.Message.Should().Contain("366");
    }

    [Fact]
    public void Given_APageBelowOne_When_Refused_Then_IsAValidationError()
    {
        var error = AuditErrors.InvalidPage;

        error.Code.Should().Be("Audit.InvalidPage");
        error.Type.Should().Be(ErrorType.Validation);
    }
}
