using CampusCanteen.Api.Features.Wallets.TopUpWallet;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Wallets.TopUpWallet;

[Trait("Decision", "D66")]
public sealed class TopUpWalletHandlerTests
{
    private const string StudentEmail = "ana.pop@info.uaic.ro";

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With(StudentEmail);
    private readonly Guid _counterId = Guid.CreateVersion7();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();
    private readonly FakeWalletRepository _wallets;

    public TopUpWalletHandlerTests() => _wallets = new FakeWalletRepository();

    [Fact]
    public async Task Given_AStudentWithAWallet_When_ToppingUp_Then_CreditsItByTheCounterInOneSave()
    {
        var wallet = WalletBuilder.Holding(_student.Id, 10m, _clock);
        var wallets = new FakeWalletRepository(wallet);
        var handler = CreateHandler(wallets);

        var result = await handler.HandleAsync(new TopUpWalletCommand(_counterId, " Ana.Pop@info.uaic.ro ", 25.50m), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new
        {
            StudentId = _student.Id,
            Email = StudentEmail,
            Name = "Ana Pop",
            Amount = 25.50m,
            Balance = 35.50m,
            CreatedAtUtc = _clock.GetUtcNow().UtcDateTime,
        });
        var entry = wallet.Entries[^1];
        result.Value.EntryId.Should().Be(entry.Id);
        entry.Kind.Should().Be(WalletEntryKind.TopUp);
        entry.ByAccountId.Should().Be(_counterId);
        entry.Reference.Should().StartWith("counter:");
        wallets.UpdateCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AStudentWithNoWallet_When_ToppingUp_Then_OpensTheirFirstWallet()
    {
        var handler = CreateHandler(_wallets);

        var result = await handler.HandleAsync(new TopUpWalletCommand(_counterId, StudentEmail, 500m), CancellationToken.None);

        result.Value.Balance.Should().Be(500m);
        _wallets.Wallets.Should().ContainSingle().Which.StudentId.Should().Be(_student.Id);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Theory]
    [InlineData(null, "Account.EmailRequired")]
    [InlineData("not-an-email", "Account.EmailInvalid")]
    public async Task Given_ABadEmail_When_ToppingUp_Then_ReturnsTheValidationErrorAndSavesNothing(string? email, string code)
    {
        var handler = CreateHandler(_wallets);

        var result = await handler.HandleAsync(new TopUpWalletCommand(_counterId, email, 10m), CancellationToken.None);

        result.Error.Code.Should().Be(code);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.99)]
    [InlineData(500.01)]
    [InlineData(10.005)]
    public async Task Given_AnAmountOutOfRange_When_ToppingUp_Then_ReturnsInvalidTopUpAndOpensNoWallet(double? amount)
    {
        var handler = CreateHandler(_wallets);

        var result = await handler.HandleAsync(new TopUpWalletCommand(_counterId, StudentEmail, (decimal?)amount), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.InvalidTopUp");
        _wallets.Wallets.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [InlineData("nobody@info.uaic.ro")]
    [InlineData("counter@canteen.example")]
    public async Task Given_AnEmailThatIsNoStudent_When_ToppingUp_Then_ReturnsAccountNotFound(string email)
    {
        var handler = CreateHandler(_wallets);

        var result = await handler.HandleAsync(new TopUpWalletCommand(_counterId, email, 10m), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _wallets.Wallets.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheWalletCannotBeMarked_When_ToppingUp_Then_ReturnsTheErrorAndDoesNotSave()
    {
        var wallets = new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock))
        {
            NextUpdateError = WalletErrors.NotFound(_student.Id),
        };
        var handler = CreateHandler(wallets);

        var result = await handler.HandleAsync(new TopUpWalletCommand(_counterId, StudentEmail, 10m), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_ALostRace_When_ToppingUp_Then_RetriesOnceAndSaves()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        var handler = CreateHandler(new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock)));

        var result = await handler.HandleAsync(new TopUpWalletCommand(_counterId, StudentEmail, 10m), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_TwoLostRaces_When_ToppingUp_Then_ReturnsTheConflict()
    {
        _unitOfWork.FailNextSaves(ConcurrencyErrors.Conflict, 2);
        var handler = CreateHandler(new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock)));

        var result = await handler.HandleAsync(new TopUpWalletCommand(_counterId, StudentEmail, 10m), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R39")]
    public async Task Given_AWallet_When_ToppingUp_Then_TellsTheStudentTheAmountInTheSameSave()
    {
        var handler = CreateHandler(new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 37.25m, _clock)));

        await handler.HandleAsync(new TopUpWalletCommand(_counterId, StudentEmail, 25.50m), CancellationToken.None);

        _notifications.Notifications.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            AccountId = _student.Id,
            Kind = NotificationKind.CounterTopUp,
            Amount = (decimal?)25.50m,
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R39")]
    public async Task Given_AnEmailThatIsNoStudent_When_ToppingUp_Then_TellsNobody()
    {
        var handler = CreateHandler(new FakeWalletRepository());

        await handler.HandleAsync(new TopUpWalletCommand(_counterId, "nobody@info.uaic.ro", 25.50m), CancellationToken.None);

        _notifications.Notifications.Should().BeEmpty();
    }

    private TopUpWalletHandler CreateHandler(FakeWalletRepository wallets) =>
        new(
            new FakeAccountRepository(_student, AccountBuilder.With("counter@canteen.example", AccountRole.CounterStaff)),
            wallets,
            _notifications,
            TestAudit.Trail(),
            _unitOfWork,
            _clock.ToCanteenClock());
}
