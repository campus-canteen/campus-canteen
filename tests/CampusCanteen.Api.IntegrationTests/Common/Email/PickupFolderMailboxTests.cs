using CampusCanteen.Api.Common.Email;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.IntegrationTests.Common.Email;

/// <summary>
/// <see cref="PickupFolderMailbox"/> on its own (teacher's review MIN-01, step F7, D53): the files it writes in a
/// folder of the test's own, and which code it reads back for an address, malformed and unrelated files included.
/// </summary>
public sealed class PickupFolderMailboxTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "campus-canteen-tests", Guid.CreateVersion7().ToString("N"), "mail");
    private readonly TestClock _clock = TestClock.MondayMorning();

    [Fact]
    public async Task Given_NoFolderYet_When_Sending_Then_ItIsCreatedWithOneEmlFileHoldingTheHeadersAndBody()
    {
        var mailbox = Mailbox();

        var result = await mailbox.SendAsync(new EmailMessage("ana@info.uaic.ro", "Your code 123456", "Line one\nLine two"));

        result.IsSuccess.Should().BeTrue();
        var file = Directory.GetFiles(_directory, "*.eml").Should().ContainSingle().Subject;
        var text = await File.ReadAllTextAsync(file);
        text.Should().StartWith("From: canteen@canteen.example\r\nTo: ana@info.uaic.ro\r\nSubject: Your code 123456\r\nDate: Mon, 02 Nov 2026 07:30:00 GMT\r\n");
        text.Should().EndWith("\r\n\r\nLine one\r\nLine two");
    }

    [Fact]
    public void Given_NoFolder_When_ReadingTheLatestCode_Then_ThereIsNone()
    {
        var mailbox = Mailbox();

        var latest = mailbox.LatestCodeFor("ana@info.uaic.ro");

        latest.Should().BeNull();
    }

    [Fact]
    public async Task Given_TwoCodesForAnAddress_When_ReadingTheLatestInAnotherCase_Then_ItIsTheNewerOneWithItsUtcTime()
    {
        var mailbox = Mailbox();
        await mailbox.SendAsync(new EmailMessage("ana@info.uaic.ro", "Your code 111111", "First."));
        _clock.Advance(TimeSpan.FromMinutes(2));
        await mailbox.SendAsync(new EmailMessage("ana@info.uaic.ro", "Your code 222222", "Second."));

        var latest = mailbox.LatestCodeFor("  ANA@info.uaic.ro ");

        latest.Should().Be(new LatestCode("ana@info.uaic.ro", "222222", new DateTime(2026, 11, 2, 7, 32, 0, DateTimeKind.Utc)));
        latest!.SentAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Given_CodesForSeveralAddresses_When_ReadingTheLatestForOne_Then_TheOthersAreSkipped()
    {
        var mailbox = Mailbox();
        await mailbox.SendAsync(new EmailMessage("ana@info.uaic.ro", "Your code 111111", "For Ana."));
        _clock.Advance(TimeSpan.FromMinutes(1));
        await mailbox.SendAsync(new EmailMessage("ion@info.uaic.ro", "Your code 999999", "For Ion."));

        var latest = mailbox.LatestCodeFor("ana@info.uaic.ro");

        latest!.Code.Should().Be("111111");
    }

    [Fact]
    public async Task Given_ANewerEmailWithoutACode_When_ReadingTheLatestCode_Then_TheOlderCodeIsFound()
    {
        var mailbox = Mailbox();
        await mailbox.SendAsync(new EmailMessage("ana@info.uaic.ro", "Your code 111111", "The code."));
        _clock.Advance(TimeSpan.FromMinutes(1));
        await mailbox.SendAsync(new EmailMessage("ana@info.uaic.ro", "Your order for Tuesday 3 November", "No code here."));

        var latest = mailbox.LatestCodeFor("ana@info.uaic.ro");

        latest!.Code.Should().Be("111111");
    }

    [Fact]
    public async Task Given_ASubjectWithALongerNumber_When_ReadingTheLatestCode_Then_OnlyAWholeSixDigitNumberCounts()
    {
        var mailbox = Mailbox();
        await mailbox.SendAsync(new EmailMessage("ana@info.uaic.ro", "Order 12345678", "Not a code."));

        var latest = mailbox.LatestCodeFor("ana@info.uaic.ro");

        latest.Should().BeNull();
    }

    [Fact]
    public async Task Given_MalformedFilesBesideAGoodOne_When_ReadingTheLatestCode_Then_TheyAreSkipped()
    {
        var mailbox = Mailbox();
        await mailbox.SendAsync(new EmailMessage("ana@info.uaic.ro", "Your code 111111", "The code."));
        // Newer names, so they are read first: headers without a colon, one with no Subject, and an empty file.
        await File.WriteAllTextAsync(Path.Combine(_directory, "9999999999999999997-a.eml"), "no colon here\r\n: starts with one\r\n\r\nbody 222222");
        await File.WriteAllTextAsync(Path.Combine(_directory, "9999999999999999998-b.eml"), "To: ana@info.uaic.ro\r\nDate: Mon, 02 Nov 2026 07:40:00 GMT\r\n\r\n333333");
        await File.WriteAllTextAsync(Path.Combine(_directory, "9999999999999999999-c.eml"), "");
        await File.WriteAllTextAsync(Path.Combine(_directory, "not-an-email.txt"), "To: ana@info.uaic.ro\r\nSubject: Your code 444444\r\n");

        var latest = mailbox.LatestCodeFor("ana@info.uaic.ro");

        latest!.Code.Should().Be("111111");
    }

    public void Dispose()
    {
        var root = Path.GetDirectoryName(_directory)!;
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private PickupFolderMailbox Mailbox() => new(_directory, "canteen@canteen.example", _clock);
}
