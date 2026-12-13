using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.VerifyRegistration;
using CampusCanteen.Domain.Accounts;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Accounts.VerifyRegistration;

public class VerifyRegistrationHandlerTests
{
    private const string Email = "ana@info.uaic.ro";
    private const string Code = "123456";

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly FakeAccountRepository _accounts = new();
    private readonly FakePendingRegistrationRepository _registrations = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly PendingRegistration _pending;

    public VerifyRegistrationHandlerTests()
    {
        _pending = PendingRegistration.Start(
            new NewRegistration(Email, "Ana Pop", "hashed:correct-horse", "hashed:" + Code), _clock.GetUtcNow().UtcDateTime, VerificationPolicy.Default);
        _ = _registrations.AddAsync(_pending).Result;
    }

    private VerifyRegistrationHandler Handler => new(
        _accounts, _registrations, _hasher, _unitOfWork, _clock.ToCanteenClock(),
        Options.Create(new StudentSignUpOptions { StudentEmailDomains = ["info.uaic.ro"] }));

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_TheRightCode_When_Verifying_Then_MakesTheStudentRemovesTheSignUpAndSavesOnce()
    {
        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(" ANA@info.uaic.ro ", " 123456 "), CancellationToken.None);

        result.Value.Email.Should().Be(Email);
        result.Value.Name.Should().Be("Ana Pop");
        result.Value.Role.Should().Be("Student");
        var account = _accounts.Accounts.Should().ContainSingle().Subject;
        account.Id.Should().Be(result.Value.Id);
        account.PasswordHash.Should().Be("hashed:correct-horse");
        _registrations.Registrations.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData(null)]
    public async Task Given_NoEmail_When_Verifying_Then_ReturnsEmailRequired(string? email)
    {
        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(email, Code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.EmailRequired");
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_NoSignUpForTheEmail_When_Verifying_Then_ReturnsRegistrationNotFound()
    {
        var result = await Handler.HandleAsync(new VerifyRegistrationCommand("bob@info.uaic.ro", Code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.RegistrationNotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [InlineData("654321")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12345a")]
    [InlineData("")]
    [InlineData(null)]
    [Trait("Rule", "R24")]
    public async Task Given_AnythingButTheCode_When_Verifying_Then_ReturnsCodeWrongAndSavesTheAttempt(string? code)
    {
        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeWrong");
        _pending.FailedAttempts.Should().Be(1);
        _registrations.UpdateCount.Should().Be(1);
        _accounts.Accounts.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_TheCodesLifetimeOver_When_Verifying_Then_ReturnsCodeExpiredAndMakesNoAccount()
    {
        _clock.Advance(TimeSpan.FromMinutes(15));

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, Code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeExpired");
        _accounts.Accounts.Should().BeEmpty();
        _registrations.Registrations.Should().ContainSingle();
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_AnAccountMadeMeanwhileForTheEmail_When_Verifying_Then_ReturnsEmailTakenAndEndsTheSignUp()
    {
        await _accounts.AddAsync(AccountBuilder.With(Email));

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, Code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.EmailTaken");
        _accounts.Accounts.Should().ContainSingle();
        _registrations.Registrations.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_RemoveFails_When_EndingASignUpWhoseEmailIsTaken_Then_ReturnsTheErrorAndDoesNotSave()
    {
        await _accounts.AddAsync(AccountBuilder.With(Email));
        _registrations.NextRemoveError = AccountErrors.RegistrationNotFound;

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, Code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.RegistrationNotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_SaveFails_When_EndingASignUpWhoseEmailIsTaken_Then_ReturnsTheSaveError()
    {
        await _accounts.AddAsync(AccountBuilder.With(Email));
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, Code), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_UpdateFails_When_CountingAWrongCode_Then_ReturnsTheErrorAndDoesNotSave()
    {
        _registrations.NextUpdateError = AccountErrors.RegistrationNotFound;

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, "000000"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.RegistrationNotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_SaveFails_When_CountingAWrongCode_Then_ReturnsTheSaveError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, "000000"), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_AddFails_When_Verifying_Then_ReturnsTheErrorAndDoesNotSave()
    {
        _accounts.NextAddError = AccountErrors.DuplicateId(Guid.Empty);

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, Code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.DuplicateId");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_RemoveFails_When_Verifying_Then_ReturnsTheErrorAndDoesNotSave()
    {
        _registrations.NextRemoveError = AccountErrors.RegistrationNotFound;

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, Code), CancellationToken.None);

        result.Error.Code.Should().Be("Account.RegistrationNotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_SaveFails_When_Verifying_Then_ReturnsTheSaveError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new VerifyRegistrationCommand(Email, Code), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }
}
