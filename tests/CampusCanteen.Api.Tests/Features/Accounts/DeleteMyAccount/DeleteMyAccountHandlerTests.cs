using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Accounts.DeleteMyAccount;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Accounts.DeleteMyAccount;

public class DeleteMyAccountHandlerTests
{
    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeOrderRepository _orders = new();
    private readonly FakeAccountRepository _accounts;
    private readonly SignInThrottle _throttle = new(TestClock.MondayMorning(), Options.Create(new CanteenOptions()));
    private FakeWalletRepository _wallets = new();

    public DeleteMyAccountHandlerTests() => _accounts = new(_student);

    private DeleteMyAccountHandler Handler =>
        new(_accounts, _orders, _wallets, new FakePasswordHasher(), _clock.ToCanteenClock(), _unitOfWork, _throttle);

    private static DateOnly Monday => new(2026, 11, 2);

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_NothingToCollectAndNoWallet_When_Deleting_Then_RemovesTheAccountAndSavesOnce()
    {
        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _accounts.Accounts.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AnEmptyWallet_When_Deleting_Then_MarksTheWalletSoARacingTopUpConflicts()
    {
        _wallets = new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 0m, _clock));

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _wallets.UpdateCount.Should().Be(1);
        _accounts.Accounts.Should().BeEmpty();
    }

    [Theory]
    [Trait("Rule", "R37")]
    [InlineData("not-the-password")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Given_AWrongPassword_When_Deleting_Then_ReturnsCurrentPasswordWrongAndKeepsTheAccount(string? password)
    {
        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CurrentPasswordWrong");
        _accounts.Accounts.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AnOrderToCollectToday_When_Deleting_Then_ReturnsHasOrderToCollect()
    {
        await _orders.AddAsync(PlacedOn(Monday));

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.HasOrderToCollect");
        _accounts.Accounts.Should().ContainSingle();
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_OnlyAPlacedOrderOfAPastDay_When_Deleting_Then_RemovesTheAccount()
    {
        await _orders.AddAsync(PlacedOn(Monday.AddDays(-3)));

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_ACancelledOrderOfALaterDay_When_Deleting_Then_RemovesTheAccount()
    {
        var order = PlacedOn(Monday.AddDays(1));
        order.Cancel(_clock.GetUtcNow().UtcDateTime, _clock.GetUtcNow().UtcDateTime.AddDays(2));
        await _orders.AddAsync(order);

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_MoneyInTheWallet_When_Deleting_Then_ReturnsWalletNotEmptyAndMarksNothing()
    {
        _wallets = new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 0.01m, _clock));

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.WalletNotEmpty");
        _wallets.UpdateCount.Should().Be(0);
        _accounts.Accounts.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_AnAccountGoneSinceTheSessionCheck_When_Deleting_Then_ReturnsNotFound()
    {
        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(Guid.CreateVersion7(), AccountBuilder.Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }

    [Fact]
    public async Task Given_TheWalletGoneBeforeItIsMarked_When_Deleting_Then_ReturnsTheStoresErrorAndRemovesNothing()
    {
        _wallets = new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 0m, _clock)) { NextUpdateError = WalletErrors.NotFound(_student.Id) };

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        _accounts.Accounts.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_TheAccountRemovedMeanwhile_When_Deleting_Then_ReturnsNotFoundAndSavesNothing()
    {
        var gone = AccountBuilder.With("gone@info.uaic.ro");
        var accounts = new FakeAccountRepository(_student);
        var handler = new DeleteMyAccountHandler(
            new RemovingAccountRepository(accounts, gone), _orders, _wallets, new FakePasswordHasher(), _clock.ToCanteenClock(), _unitOfWork, _throttle);

        var result = await handler.HandleAsync(new DeleteMyAccountCommand(gone.Id, AccountBuilder.Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveFails_When_Deleting_Then_ReturnsItsError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.Error.Should().Be(ConcurrencyErrors.Conflict);
    }

    private Order PlacedOn(DateOnly date) =>
        Order.Place(_student.Id, date, DailyMenuBuilder.On(date, Guid.CreateVersion7()).Slots[0].Window, _clock.GetUtcNow().UtcDateTime, [new NewOrderLine(Guid.CreateVersion7(), 1)]).Value;

    /// <summary>Finds <paramref name="found"/> by id, as a store read before a racing request removed it.</summary>
    private sealed class RemovingAccountRepository(FakeAccountRepository inner, Account found) : IAccountRepository
    {
        public Task<Result<Account>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result<Account>.Success(found));

        public Task<Result> RemoveAsync(Account account, CancellationToken cancellationToken = default) => inner.RemoveAsync(account, cancellationToken);

        public Task<Result<Account>> AddAsync(Account account, CancellationToken cancellationToken = default) => inner.AddAsync(account, cancellationToken);

        public Task<Result<Account>> GetByEmailAsync(string email, CancellationToken cancellationToken = default) => inner.GetByEmailAsync(email, cancellationToken);

        public Task<bool> ExistsWithEmailAsync(string email, CancellationToken cancellationToken = default) => inner.ExistsWithEmailAsync(email, cancellationToken);

        public Task<IReadOnlyList<Account>> GetStaffAsync(CancellationToken cancellationToken = default) => inner.GetStaffAsync(cancellationToken);

        public Task<Result<Account>> UpdateAsync(Account account, CancellationToken cancellationToken = default) => inner.UpdateAsync(account, cancellationToken);
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FiveWrongPasswords_When_DeletingWithTheRightOne_Then_ReturnsTooManySignInsAndKeepsTheAccount()
    {
        await WrongPasswordsAsync(5);

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.TooManySignIns");
        _accounts.Accounts.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FourWrongPasswords_When_DeletingWithTheRightOne_Then_RemovesTheAccount()
    {
        await WrongPasswordsAsync(4);

        var result = await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, AccountBuilder.Password), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _accounts.Accounts.Should().BeEmpty();
    }

    private async Task WrongPasswordsAsync(int times)
    {
        for (var i = 0; i < times; i++)
        {
            await Handler.HandleAsync(new DeleteMyAccountCommand(_student.Id, "wrong-password"), CancellationToken.None);
        }
    }
}
