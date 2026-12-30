using CampusCanteen.Api.Features.Notifications.RunNotifications;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Tests.Features.Notifications.RunNotifications;

[Trait("Rule", "R40")]
public sealed class NotificationEmailTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);
    private static readonly TimeOnly Cutoff = new(10, 0);

    [Theory]
    [InlineData(null, "Ciorbă is back for Monday 2 November 2026")]
    [InlineData("ro", "Ciorbă e din nou disponibil pentru luni, 2 noiembrie 2026")]
    [InlineData("fr", "Ciorbă est de retour pour le lundi 2 novembre 2026")]
    public void Given_ADishBack_When_Written_Then_TheSubjectNamesTheDishAndTheDayInTheAccountsLanguage(string? language, string subject)
    {
        var account = Student(language);

        var email = NotificationEmail.Create(account, Notification.DishBack(account.Id, Monday, Guid.CreateVersion7(), "Ciorbă", Now), Cutoff);

        email.To.Should().Be("ana@info.uaic.ro");
        email.Subject.Should().Be(subject);
        email.HtmlBody.Should().BeNull();
    }

    [Fact]
    public void Given_ADishBack_When_Written_Then_TheTextSaysNoPortionIsHeldAndWhereToTurnItOff()
    {
        var account = Student(null);

        var email = NotificationEmail.Create(account, Notification.DishBack(account.Id, Monday, Guid.CreateVersion7(), "Ciorbă", Now), Cutoff);

        email.Body.Should().StartWith("Hello Ana Pop,\n").And.Contain("No portion is held for you.").And.EndWith("where you can turn it off.");
    }

    [Theory]
    [InlineData(null, "Orders close at 10:00")]
    [InlineData("ro", "Comenzile se închid la ora 10:00")]
    [InlineData("fr", "Les commandes ferment à 10:00")]
    [Trait("Rule", "R42")]
    public void Given_AReminder_When_Written_Then_TheTextGivesTheCutoff(string? language, string text)
    {
        var account = Student(language);

        var email = NotificationEmail.Create(account, Notification.CutoffReminder(account.Id, Monday, Now), Cutoff);

        email.Body.Should().Contain(text);
    }

    [Theory]
    [InlineData(null, "50.00 RON added to your CampusCanteen wallet")]
    [InlineData("fr", "50,00 RON ajoutés à votre porte-monnaie CampusCanteen")]
    public void Given_ATopUp_When_Written_Then_TheAmountIsInTheLanguagesFormat(string? language, string subject)
    {
        var account = Student(language);

        var email = NotificationEmail.Create(account, Notification.TopUpCredited(account.Id, 50m, Now), Cutoff);

        email.Subject.Should().Be(subject);
    }

    [Theory]
    [InlineData(null, "the counter added 50.00 RON in cash to your wallet.", "the counter paid your whole balance out in cash: 50.00 RON.")]
    [InlineData("ro", "ghișeul a adăugat 50,00 RON în numerar", "ghișeul ți-a plătit tot soldul în numerar: 50,00 RON.")]
    [InlineData("fr", "le comptoir a ajouté 50,00 RON en espèces", "le comptoir vous a remis tout votre solde en espèces : 50,00 RON.")]
    public void Given_MoneyMovedAtTheCounter_When_Written_Then_TheTextSaysWhichWayAndHowMuch(string? language, string topUp, string payOut)
    {
        var account = Student(language);

        var added = NotificationEmail.Create(account, Notification.CounterTopUp(account.Id, 50m, Now), Cutoff);
        var paid = NotificationEmail.Create(account, Notification.CounterPayOut(account.Id, 50m, Now), Cutoff);

        added.Body.Should().Contain(topUp);
        paid.Body.Should().Contain(payOut);
        added.Subject.Should().NotBe(paid.Subject);
    }

    [Theory]
    [InlineData(null, null, "marked as not picked up.\n")]
    [InlineData(null, 23.5, "The 23.50 RON paid from your wallet is not refunded.")]
    [InlineData("ro", 23.5, "Cei 23,50 RON plătiți din portofel nu se returnează.")]
    [InlineData("fr", null, "a été marquée comme non retirée.\n")]
    public void Given_ANoShow_When_Written_Then_TheTextSaysTheChargeKeptOnlyWhenThereIsOne(string? language, double? kept, string text)
    {
        var account = Student(language);
        var notification = Notification.NoShowRecorded(account.Id, Guid.CreateVersion7(), Monday, (decimal?)kept, Now);

        var email = NotificationEmail.Create(account, notification, Cutoff);

        email.Body.Should().Contain(text);
    }

    private static Account Student(string? language)
    {
        var account = AccountBuilder.With("ana@info.uaic.ro");
        account.ChangeProfile(new ProfileChange("Ana Pop", language, null));
        return account;
    }
}
