using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Domain.Tests.Notifications;

/// <summary>R40 (D70): the kinds of notification by name, as the profile sends the email choices.</summary>
public class NotificationKindListTests
{
    [Fact]
    [Trait("Rule", "R40")]
    public void Given_NamesInAnyCase_When_Parsing_Then_ReturnsTheirFlags()
    {
        var result = NotificationKindList.Parse([" dishback ", "NOSHOWRECORDED"]);

        result.Value.Should().Be(NotificationKind.DishBack | NotificationKind.NoShowRecorded);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_NoNames_When_Parsing_Then_ReturnsNone()
    {
        NotificationKindList.Parse(null).Value.Should().Be(NotificationKind.None);
        NotificationKindList.Parse([]).Value.Should().Be(NotificationKind.None);
    }

    [Theory]
    [InlineData("Newsletter")]
    [InlineData("None")]
    [InlineData(null)]
    [Trait("Rule", "R40")]
    public void Given_AnUnknownName_When_Parsing_Then_ReturnsUnknownKind(string? name)
    {
        var result = NotificationKindList.Parse(["DishBack", name]);

        result.Error.Code.Should().Be("Notification.UnknownKind");
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_Flags_When_Naming_Then_ListsThemInTheListOrder()
    {
        var names = NotificationKindList.Names(NotificationKind.NoShowRecorded | NotificationKind.CutoffReminder);

        names.Should().Equal("CutoffReminder", "NoShowRecorded");
    }

    [Fact]
    public void Given_EveryKind_When_CheckingTheList_Then_AllIsFromItAndAnotherBitIsNot()
    {
        NotificationKindList.IsFromList(NotificationKindList.All).Should().BeTrue();
        NotificationKindList.IsFromList((NotificationKind)16).Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_ANameTwice_When_Parsing_Then_ReturnsItsFlagOnce()
    {
        var result = NotificationKindList.Parse(["DishBack", "dishback"]);

        result.Value.Should().Be(NotificationKind.DishBack);
    }
}
