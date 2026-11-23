using CampusCanteen.Api.Features.Accounts.RegisterStudent;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.RegisterStudent;

public class RegisterStudentHandlerTests
{
    private readonly FakeAccountRepository _accounts = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private RegisterStudentHandler Handler => new(_accounts, _hasher, _unitOfWork);

    [Fact]
    public async Task Given_ValidDetails_When_Registering_Then_StoresAStudentWithTheHashOnlySavesOnceAndReturnsIt()
    {
        var result = await Handler.HandleAsync(new RegisterStudentCommand(" Ana@Student.Example ", " Ana Pop ", "correct-horse"), CancellationToken.None);

        result.Value.Email.Should().Be("ana@student.example");
        result.Value.Name.Should().Be("Ana Pop");
        result.Value.Role.Should().Be("Student");
        var stored = _accounts.Accounts.Should().ContainSingle().Subject;
        stored.Id.Should().Be(result.Value.Id);
        stored.Role.Should().Be(AccountRole.Student);
        stored.PasswordHash.Should().Be("hashed:correct-horse");
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ShortPassword_When_Registering_Then_ReturnsPasswordTooShortAndHashesNothing()
    {
        var result = await Handler.HandleAsync(new RegisterStudentCommand("ana@student.example", "Ana", "short"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.PasswordTooShort");
        _hasher.HashCount.Should().Be(0);
        _accounts.Accounts.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_EmailTakenInOtherCase_When_Registering_Then_ReturnsEmailTakenAndStoresNothing()
    {
        await _accounts.AddAsync(AccountBuilder.With("ana@student.example"));

        var result = await Handler.HandleAsync(new RegisterStudentCommand("ANA@student.example", "Another Ana", "correct-horse"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.EmailTaken");
        _accounts.Accounts.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AddFails_When_Registering_Then_ReturnsTheErrorAndDoesNotSave()
    {
        _accounts.NextAddError = AccountErrors.DuplicateId(Guid.Empty);

        var result = await Handler.HandleAsync(new RegisterStudentCommand("ana@student.example", "Ana", "correct-horse"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.DuplicateId");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_ARacingRequestTookTheEmail_When_Saving_Then_ReturnsConcurrencyConflict()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new RegisterStudentCommand("ana@student.example", "Ana", "correct-horse"), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }
}
