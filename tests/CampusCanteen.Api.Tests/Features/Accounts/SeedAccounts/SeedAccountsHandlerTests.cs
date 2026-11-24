using CampusCanteen.Api.Features.Accounts.SeedAccounts;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.SeedAccounts;

public class SeedAccountsHandlerTests
{
    private readonly FakeAccountRepository _accounts = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private SeedAccountsHandler Handler => new(_accounts, new FakePasswordHasher(), _unitOfWork);

    private static SeedAccount Seed(string email, AccountRole role, string password = "dev-password", string? totpSecret = null) =>
        new() { Email = email, Name = $"{role} (SYNTHETIC)", Password = password, Role = role, TotpSecret = totpSecret };

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_AnAdministratorWithoutATotpSecret_When_Seeding_Then_ReturnsTotpSecretInvalidAndSavesNothing()
    {
        var command = new SeedAccountsCommand([Seed("manager@canteen.example", AccountRole.Manager), Seed("admin@canteen.example", AccountRole.Administrator)]);

        var result = await Handler.HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("Account.TotpSecretInvalid");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TwoNewStaffAccounts_When_Seeding_Then_MakesBothWithTheirRolesAndSavesOnce()
    {
        var command = new SeedAccountsCommand([Seed("manager@canteen.example", AccountRole.Manager), Seed("admin@canteen.example", AccountRole.Administrator, totpSecret: AccountBuilder.TotpSecret)]);

        var result = await Handler.HandleAsync(command, CancellationToken.None);

        result.Value.Should().Be(2);
        _accounts.Accounts.Select(a => (a.Email, a.Role)).Should().Equal(
            ("manager@canteen.example", AccountRole.Manager),
            ("admin@canteen.example", AccountRole.Administrator));
        _accounts.Accounts[0].PasswordHash.Should().Be("hashed:dev-password");
        _accounts.Accounts[1].TotpSecret.Should().Be(AccountBuilder.TotpSecret);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AnAccountThatExists_When_Seeding_Then_LeavesItAsItIsAndMakesOnlyTheNewOne()
    {
        var existing = AccountBuilder.With("manager@canteen.example", AccountRole.Manager, "changed-by-hand");
        await _accounts.AddAsync(existing);
        var command = new SeedAccountsCommand([Seed("Manager@Canteen.Example", AccountRole.Manager), Seed("counter@canteen.example", AccountRole.CounterStaff)]);

        var result = await Handler.HandleAsync(command, CancellationToken.None);

        result.Value.Should().Be(1);
        _accounts.Accounts.Should().HaveCount(2);
        _accounts.Accounts[0].Should().BeSameAs(existing);
        existing.PasswordHash.Should().Be("hashed:changed-by-hand");
    }

    [Fact]
    public async Task Given_AnEntryWithAShortPassword_When_Seeding_Then_ReturnsItsErrorAndSavesNothing()
    {
        var command = new SeedAccountsCommand([Seed("manager@canteen.example", AccountRole.Manager), Seed("admin@canteen.example", AccountRole.Administrator, "short")]);

        var result = await Handler.HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("Account.PasswordTooShort");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AddFails_When_Seeding_Then_ReturnsTheErrorAndSavesNothing()
    {
        _accounts.NextAddError = AccountErrors.DuplicateId(Guid.Empty);

        var result = await Handler.HandleAsync(new SeedAccountsCommand([Seed("manager@canteen.example", AccountRole.Manager)]), CancellationToken.None);

        result.Error.Code.Should().Be("Account.DuplicateId");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveFails_When_Seeding_Then_ReturnsTheSaveError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new SeedAccountsCommand([Seed("manager@canteen.example", AccountRole.Manager)]), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }
}
