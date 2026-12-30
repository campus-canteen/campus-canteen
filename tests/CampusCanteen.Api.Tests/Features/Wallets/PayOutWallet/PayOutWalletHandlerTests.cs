using CampusCanteen.Api.Features.Wallets.PayOutWallet;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Wallets.PayOutWallet;

[Trait("Decision", "D66")]
public sealed class PayOutWalletHandlerTests
{
    private const string StudentEmail = "ana.pop@info.uaic.ro";

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With(StudentEmail);
    private readonly Guid _counterId = Guid.CreateVersion7();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();

    [Fact]
    public async Task Given_AWalletWithMoney_When_PayingOut_Then_PaysTheWholeBalanceAndLeavesZero()
    {
        var wallet = WalletBuilder.Holding(_student.Id, 37.25m, _clock);
        var wallets = new FakeWalletRepository(wallet);
        var handler = CreateHandler(wallets);

        var result = await handler.HandleAsync(new PayOutWalletCommand(_counterId, StudentEmail), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new
        {
            StudentId = _student.Id,
            Email = StudentEmail,
            Name = "Ana Pop",
            Amount = 37.25m,
            Balance = 0m,
            CreatedAtUtc = _clock.GetUtcNow().UtcDateTime,
        });
        wallet.Balance.Should().Be(0m);
        wallet.Entries[^1].Kind.Should().Be(WalletEntryKind.Payout);
        wallet.Entries[^1].ByAccountId.Should().Be(_counterId);
        result.Value.EntryId.Should().Be(wallet.Entries[^1].Id);
        wallets.UpdateCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_NoWallet_When_PayingOut_Then_ReturnsWalletEmpty()
    {
        var handler = CreateHandler(new FakeWalletRepository());

        var result = await handler.HandleAsync(new PayOutWalletCommand(_counterId, StudentEmail), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.Empty");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnEmptyWallet_When_PayingOut_Then_ReturnsWalletEmptyAndAddsNoEntry()
    {
        var wallet = WalletBuilder.Holding(_student.Id, 0m, _clock);
        var wallets = new FakeWalletRepository(wallet);
        var handler = CreateHandler(wallets);

        var result = await handler.HandleAsync(new PayOutWalletCommand(_counterId, StudentEmail), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.Empty");
        wallet.Entries.Should().BeEmpty();
        wallets.UpdateCount.Should().Be(0);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [InlineData(null, "Account.EmailRequired")]
    [InlineData("not-an-email", "Account.EmailInvalid")]
    [InlineData("nobody@info.uaic.ro", "Account.NotFound")]
    [InlineData("counter@canteen.example", "Account.NotFound")]
    public async Task Given_AnEmailThatIsNoStudent_When_PayingOut_Then_ReturnsTheErrorAndSavesNothing(string? email, string code)
    {
        var handler = CreateHandler(new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock)));

        var result = await handler.HandleAsync(new PayOutWalletCommand(_counterId, email), CancellationToken.None);

        result.Error.Code.Should().Be(code);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheWalletCannotBeMarked_When_PayingOut_Then_ReturnsTheErrorAndDoesNotSave()
    {
        var wallets = new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock))
        {
            NextUpdateError = WalletErrors.NotFound(_student.Id),
        };
        var handler = CreateHandler(wallets);

        var result = await handler.HandleAsync(new PayOutWalletCommand(_counterId, StudentEmail), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_ATopUpWonTheRace_When_PayingOut_Then_RetriesOnceAndPaysOutWhatTheWalletHoldsNow()
    {
        var wallet = WalletBuilder.Holding(_student.Id, 10m, _clock);
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        // The retry reads the wallet again; here the racing top-up's 5 RON is what it holds after the first payout.
        _unitOfWork.OnReset = () => wallet.TopUp(5m, "race:top-up", _counterId, _clock.GetUtcNow().UtcDateTime);
        var handler = CreateHandler(new FakeWalletRepository(wallet));

        var result = await handler.HandleAsync(new PayOutWalletCommand(_counterId, StudentEmail), CancellationToken.None);

        result.Value.Amount.Should().Be(5m);
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_TwoLostRaces_When_PayingOut_Then_ReturnsTheConflict()
    {
        var wallet = WalletBuilder.Holding(_student.Id, 10m, _clock);
        _unitOfWork.FailNextSaves(ConcurrencyErrors.Conflict, 2);
        _unitOfWork.OnReset = () => wallet.TopUp(5m, "race:top-up", _counterId, _clock.GetUtcNow().UtcDateTime);
        var handler = CreateHandler(new FakeWalletRepository(wallet));

        var result = await handler.HandleAsync(new PayOutWalletCommand(_counterId, StudentEmail), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R39")]
    public async Task Given_AWallet_When_PayingOut_Then_TellsTheStudentTheAmountInTheSameSave()
    {
        var handler = CreateHandler(new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 37.25m, _clock)));

        await handler.HandleAsync(new PayOutWalletCommand(_counterId, StudentEmail), CancellationToken.None);

        _notifications.Notifications.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            AccountId = _student.Id,
            Kind = NotificationKind.CounterPayOut,
            Amount = (decimal?)37.25m,
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R39")]
    public async Task Given_AnEmailThatIsNoStudent_When_PayingOut_Then_TellsNobody()
    {
        var handler = CreateHandler(new FakeWalletRepository());

        await handler.HandleAsync(new PayOutWalletCommand(_counterId, "nobody@info.uaic.ro"), CancellationToken.None);

        _notifications.Notifications.Should().BeEmpty();
    }

    private PayOutWalletHandler CreateHandler(FakeWalletRepository wallets) =>
        new(
            new FakeAccountRepository(_student, AccountBuilder.With("counter@canteen.example", AccountRole.CounterStaff)),
            wallets,
            _notifications,
            TestAudit.Trail(),
            _unitOfWork,
            _clock.ToCanteenClock());
}
