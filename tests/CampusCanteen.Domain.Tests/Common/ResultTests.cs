namespace CampusCanteen.Domain.Tests.Common;

public class ResultTests
{
    private static readonly Error SomeError = Error.Validation("Test.Invalid", "Something is invalid.");

    [Fact]
    public void Given_Nothing_When_CreatingSuccess_Then_IsSuccessAndNotFailure()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
    }

    [Fact]
    public void Given_SuccessfulResult_When_ReadingError_Then_Throws()
    {
        var result = Result.Success();

        var read = () => result.Error;

        read.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Given_Error_When_ConvertedToResult_Then_IsFailureWithThatError()
    {
        Result result = SomeError;

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(SomeError);
    }

    [Fact]
    public void Given_NullError_When_CreatingFailure_Then_Throws()
    {
        var create = () => Result.Failure(null!);

        create.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_Value_When_ConvertedToResultOfT_Then_IsSuccessWithThatValue()
    {
        Result<int> result = 42;

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Given_Error_When_ConvertedToResultOfT_Then_IsFailureWithThatError()
    {
        Result<int> result = SomeError;

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(SomeError);
    }

    [Fact]
    public void Given_FailedResult_When_ReadingValue_Then_ThrowsNamingTheErrorCode()
    {
        Result<int> result = SomeError;

        var read = () => result.Value;

        read.Should().Throw<InvalidOperationException>().WithMessage("*Test.Invalid*");
    }

    [Fact]
    public void Given_NullValue_When_CreatingSuccess_Then_Throws()
    {
        var create = () => Result<string>.Success(null!);

        create.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_NullError_When_CreatingFailureOfT_Then_Throws()
    {
        var create = () => Result<int>.Failure(null!);

        create.Should().Throw<ArgumentNullException>();
    }
}
