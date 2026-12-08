using CampusCanteen.Api.Common.Email;

namespace CampusCanteen.Api.Tests.Common.Email;

public class EmailTextTests
{
    [Theory]
    [Trait("Decision", "D57")]
    [InlineData("ro", "ro")]
    [InlineData(" FR ", "fr")]
    [InlineData("en", "en")]
    [InlineData("de", "en")]
    [InlineData(null, "en")]
    public void Given_ALanguage_When_Picking_Then_RomanianAndFrenchArePickedAndAnythingElseIsEnglish(string? language, string picked)
    {
        var result = EmailText.Pick(language, "en", "ro", "fr");

        result.Should().Be(picked);
    }

    [Fact]
    [Trait("Decision", "D63")]
    public void Given_MarkupAndLetters_When_EncodingForHtml_Then_OnlyTheFiveMarkupCharactersAreEncoded()
    {
        var result = EmailText.Html("<b>Ștefan & Zoé</b> \"l'été\" î");

        result.Should().Be("&lt;b&gt;Ștefan &amp; Zoé&lt;/b&gt; &quot;l&#39;été&quot; î");
    }
}
