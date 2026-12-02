namespace CampusCanteen.Domain.Tests.Common;

public class ErrorTests
{
    public static TheoryData<Error, ErrorType> Factories => new()
    {
        { Error.Validation("X.Code", "message"), ErrorType.Validation },
        { Error.NotFound("X.Code", "message"), ErrorType.NotFound },
        { Error.Conflict("X.Code", "message"), ErrorType.Conflict },
        { Error.BusinessRule("X.Code", "message"), ErrorType.BusinessRule },
        { Error.Unauthorized("X.Code", "message"), ErrorType.Unauthorized },
        { Error.TooManyRequests("X.Code", "message"), ErrorType.TooManyRequests },
        { Error.Unavailable("X.Code", "message"), ErrorType.Unavailable },
    };

    [Theory]
    [MemberData(nameof(Factories))]
    public void Given_Factory_When_CreatingError_Then_CarriesCodeMessageAndType(Error error, ErrorType expectedType)
    {
        var type = error.Type;

        type.Should().Be(expectedType);
        error.Code.Should().Be("X.Code");
        error.Message.Should().Be("message");
    }

    [Fact]
    public void Given_ConcurrencyConflict_When_Read_Then_IsAConflictWithItsCode()
    {
        var error = ConcurrencyErrors.Conflict;

        error.Code.Should().Be("Concurrency.Conflict");
        error.Type.Should().Be(ErrorType.Conflict);
    }
}
