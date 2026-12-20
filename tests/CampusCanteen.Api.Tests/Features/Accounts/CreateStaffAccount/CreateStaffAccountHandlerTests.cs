using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.CreateStaffAccount;

public class CreateStaffAccountHandlerTests
{
    private readonly FakeAccountRepository _accounts = new(AccountBuilder.With("ana@student.example"));
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAuditLogRepository _audit = new();

    private CreateStaffAccountHandler Handler => new(_accounts, _hasher, TestAudit.Trail(_audit), _unitOfWork);

    private static CreateStaffAccountCommand Command(
        string? email = "Cook@Canteen.Example", string? password = "first-password", string? role = "CounterStaff") =>
        new(email, " Ion Cook ", password, role) { ByAccountId = TestAudit.Actor };

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AValidStaffAccount_When_Creating_Then_StoresItActiveWithItsRoleAndSavesOnce()
    {
        var result = await Handler.HandleAsync(Command(), CancellationToken.None);

        result.Value.Email.Should().Be("cook@canteen.example");
        result.Value.Name.Should().Be("Ion Cook");
        result.Value.Role.Should().Be("CounterStaff");
        result.Value.IsActive.Should().BeTrue();
        _accounts.Accounts[1].PasswordHash.Should().Be("hashed:first-password");
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AShortPassword_When_Creating_Then_ReturnsPasswordTooShortAndHashesNothing()
    {
        var result = await Handler.HandleAsync(Command(password: "short"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.PasswordTooShort");
        _hasher.HashCount.Should().Be(0);
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData(null)]
    [InlineData("Student")]
    [InlineData("Administrator")]
    public async Task Given_ARoleThatIsNotStaff_When_Creating_Then_ReturnsRoleNotStaffAndSavesNothing(string? role)
    {
        var result = await Handler.HandleAsync(Command(role: role), CancellationToken.None);

        result.Error.Code.Should().Be("Account.RoleNotStaff");
        _accounts.Accounts.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_BadEmailAndBadRole_When_Creating_Then_ReturnsTheEmailErrorFirst()
    {
        var result = await Handler.HandleAsync(Command(email: "not-an-email", role: "Student"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.EmailInvalid");
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_AStudentHasTheEmail_When_Creating_Then_ReturnsEmailTaken()
    {
        var result = await Handler.HandleAsync(Command(email: "ANA@student.example"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.EmailTaken");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AddFails_When_Creating_Then_ReturnsTheErrorAndSavesNothing()
    {
        _accounts.NextAddError = AccountErrors.DuplicateId(Guid.Empty);

        var result = await Handler.HandleAsync(Command(), CancellationToken.None);

        result.Error.Code.Should().Be("Account.DuplicateId");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveFails_When_Creating_Then_ReturnsTheSaveError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(Command(), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }
}
