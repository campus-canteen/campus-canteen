using System.Text;

using CampusCanteen.Api.Common;

namespace CampusCanteen.Api.Tests.Common;

/// <summary>The API's CSV follows the frontend's <c>core/export/csv.ts</c> rules (D51), so both exports open alike.</summary>
public sealed class CsvTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("Tomato soup", "Tomato soup")]
    [InlineData("3,2,4", "\"3,2,4\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("two\nlines", "\"two\nlines\"")]
    [InlineData(" edge", "\" edge\"")]
    [InlineData("edge ", "\"edge \"")]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("+1", "'+1")]
    [InlineData("-1", "'-1")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("=1,2", "\"'=1,2\"")]
    public void Given_AValue_When_WritingItsCell_Then_ItIsGuardedAndQuotedAsRfc4180Asks(string? value, string expected)
    {
        var cell = Csv.Cell(value);

        cell.Should().Be(expected);
    }

    [Fact]
    public void Given_AHeaderAndRows_When_Writing_Then_EveryLineEndsWithCrlf()
    {
        var text = Csv.Write(["Day", "Dish"], [["2026-11-02", "Ciorbă"], ["2026-11-03", null]]);

        text.Should().Be("Day,Dish\r\n2026-11-02,Ciorbă\r\n2026-11-03,\r\n");
    }

    [Fact]
    public void Given_Text_When_EncodingIt_Then_TheByteOrderMarkComesFirstAndDiacriticsAreUtf8()
    {
        var bytes = Csv.ToUtf8WithBom("ș");

        bytes.Should().Equal([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("ș")]);
    }
}
