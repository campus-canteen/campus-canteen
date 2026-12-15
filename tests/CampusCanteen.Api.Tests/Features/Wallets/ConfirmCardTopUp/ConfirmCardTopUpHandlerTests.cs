using CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Logging.Abstractions;

namespace CampusCanteen.Api.Tests.Features.Wallets.ConfirmCardTopUp;

[Trait("Decision", "D67")]
public sealed class ConfirmCardTopUpHandlerTests
{
    private static readonly ConfirmCardTopUpCommand Command = new("{\"id\":\"evt_1\"}", "t=1,v1=abc");

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With("ana.pop@info.uaic.ro");
    private readonly Account _counter = AccountBuilder.With("counter@canteen.example", AccountRole.CounterStaff);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();

    [Fact]
    public async Task Given_APaidCheckoutAndNoWallet_When_Confirming_Then_OpensTheWalletAndCreditsItInOneSave()
    {
        var wallets = new FakeWalletRepository();
        var payments = Paid(_student.Id, 50m);

        var result = await CreateHandler(payments, wallets).HandleAsync(Command, CancellationToken.None);

        result.Value.Outcome.Should().Be("Credited");
        payments.LastRead.Should().Be((Command.Payload, Command.Signature));
        var wallet = wallets.Wallets.Should().ContainSingle().Subject;
        wallet.StudentId.Should().Be(_student.Id);
        wallet.Entries.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Kind = WalletEntryKind.TopUp,
            Amount = 50m,
            Reference = "card:cs_test_1",
            CreatedAtUtc = _clock.GetUtcNow().UtcDateTime,
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_APaidCheckoutAndAWallet_When_Confirming_Then_AddsToIt()
    {
        var wallets = new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock));

        var result = await CreateHandler(Paid(_student.Id, 50m), wallets).HandleAsync(Command, CancellationToken.None);

        result.Value.Outcome.Should().Be("Credited");
        wallets.Wallets.Single().Balance.Should().Be(60m);
        wallets.UpdateCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_TheSameCheckoutTwice_When_Confirming_Then_CreditsOnce()
    {
        var wallets = new FakeWalletRepository();
        var handler = CreateHandler(Paid(_student.Id, 50m), wallets);
        await handler.HandleAsync(Command, CancellationToken.None);

        var again = await handler.HandleAsync(Command, CancellationToken.None);

        again.Value.Outcome.Should().Be("AlreadyCredited");
        wallets.Wallets.Single().Balance.Should().Be(50m);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ABadSignature_When_Confirming_Then_ReturnsTheErrorAndCreditsNothing()
    {
        var wallets = new FakeWalletRepository();
        var payments = new ScriptedPaymentProvider { Event = PaymentErrors.InvalidSignature };

        var result = await CreateHandler(payments, wallets).HandleAsync(Command, CancellationToken.None);

        result.Error.Code.Should().Be("Payment.InvalidSignature");
        wallets.Wallets.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnEventWithNothingToCredit_When_Confirming_Then_IsIgnored()
    {
        var wallets = new FakeWalletRepository();

        var result = await CreateHandler(new ScriptedPaymentProvider(), wallets).HandleAsync(Command, CancellationToken.None);

        result.Value.Outcome.Should().Be("Ignored");
        wallets.Wallets.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_ACheckoutOfNoStudent_When_Confirming_Then_IsIgnoredAndOpensNoWallet(bool staff)
    {
        var wallets = new FakeWalletRepository();
        var payments = Paid(staff ? _counter.Id : Guid.CreateVersion7(), 50m);

        var result = await CreateHandler(payments, wallets).HandleAsync(Command, CancellationToken.None);

        result.Value.Outcome.Should().Be("Ignored");
        wallets.Wallets.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_APaymentOfNothing_When_Confirming_Then_ReturnsTheWalletsRefusal()
    {
        var wallets = new FakeWalletRepository();

        var result = await CreateHandler(Paid(_student.Id, 0m), wallets).HandleAsync(Command, CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.InvalidAmount");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheWalletCannotBeMarked_When_Confirming_Then_ReturnsTheErrorAndDoesNotSave()
    {
        var wallets = new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock))
        {
            NextUpdateError = WalletErrors.NotFound(_student.Id),
        };

        var result = await CreateHandler(Paid(_student.Id, 50m), wallets).HandleAsync(Command, CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_TheSameEventWonTheRace_When_Confirming_Then_TheRetryFindsItCredited()
    {
        // The fake keeps the first attempt's entry, as the database does when the other delivery of the event saved it.
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        var wallets = new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock));

        var result = await CreateHandler(Paid(_student.Id, 50m), wallets).HandleAsync(Command, CancellationToken.None);

        result.Value.Outcome.Should().Be("AlreadyCredited");
        _unitOfWork.ResetCount.Should().Be(1);
        wallets.Wallets.Single().Balance.Should().Be(60m);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_TwoLostRaces_When_Confirming_Then_ReturnsTheConflictSoItIsSentAgain()
    {
        _unitOfWork.FailNextSaves(ConcurrencyErrors.Conflict, 2);
        var wallets = new RereadWallets(() => new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 10m, _clock)));
        _unitOfWork.OnReset = wallets.Forget;

        var result = await CreateHandler(Paid(_student.Id, 50m), wallets).HandleAsync(Command, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.ResetCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private static ScriptedPaymentProvider Paid(Guid studentId, decimal amount) =>
        new() { Event = new PaymentEvent(new PaidTopUp("cs_test_1", studentId, amount)) };

    private ConfirmCardTopUpHandler CreateHandler(ScriptedPaymentProvider payments, IWalletRepository wallets) =>
        new(
            payments,
            new FakeAccountRepository(_student, _counter),
            wallets,
            _notifications,
            _unitOfWork,
            _clock.ToCanteenClock(),
            NullLogger<ConfirmCardTopUpHandler>.Instance);

    /// <summary>Gives the stored wallet afresh after a reset, as EF Core does, so an unsaved entry is gone.</summary>
    private sealed class RereadWallets(Func<FakeWalletRepository> stored) : IWalletRepository
    {
        private FakeWalletRepository _current = stored();

        public void Forget() => _current = stored();

        public Task<Result<Wallet>> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default) =>
            _current.GetByStudentIdAsync(studentId, cancellationToken);

        public Task<Result<Wallet>> AddAsync(Wallet wallet, CancellationToken cancellationToken = default) =>
            _current.AddAsync(wallet, cancellationToken);

        public Task<Result<Wallet>> UpdateAsync(Wallet wallet, CancellationToken cancellationToken = default) =>
            _current.UpdateAsync(wallet, cancellationToken);
    }
}
