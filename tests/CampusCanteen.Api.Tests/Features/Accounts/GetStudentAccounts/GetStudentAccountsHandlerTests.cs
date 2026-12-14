using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Accounts.GetStudentAccounts;
using CampusCanteen.Domain.Accounts;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Accounts.GetStudentAccounts;

public class GetStudentAccountsHandlerTests
{
    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ASearchAndPageTwo_When_Listing_Then_AsksForThatPageAndMapsTheRows()
    {
        var id = Guid.CreateVersion7();
        var reader = new FakeStudentAccountsReader(new StudentAccountsPage([new StudentAccountRow(id, "ana@info.uaic.ro", "Ana Pop", false)], 21));
        var handler = new GetStudentAccountsHandler(reader, Options.Create(new CanteenOptions { StudentAccountsPageSize = 10 }));

        var result = await handler.HandleAsync(new GetStudentAccountsQuery("ana", 2), CancellationToken.None);

        reader.LastRequest.Should().Be(("ana", 10, 10));
        result.Value.Page.Should().Be(2);
        result.Value.PageSize.Should().Be(10);
        result.Value.TotalCount.Should().Be(21);
        result.Value.Students.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Id = id, Email = "ana@info.uaic.ro", Name = "Ana Pop", IsActive = false });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Given_APageBelowOne_When_Listing_Then_ReturnsInvalidPageAndReadsNothing(int page)
    {
        var reader = new FakeStudentAccountsReader();
        var handler = new GetStudentAccountsHandler(reader, TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetStudentAccountsQuery(null, page), CancellationToken.None);

        result.Error.Code.Should().Be("Account.InvalidPage");
        reader.LastRequest.Should().BeNull();
    }

    [Fact]
    public async Task Given_NoStudents_When_Listing_Then_ReturnsAnEmptyPage()
    {
        var handler = new GetStudentAccountsHandler(new FakeStudentAccountsReader(), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetStudentAccountsQuery(null, 1), CancellationToken.None);

        result.Value.Students.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
        result.Value.PageSize.Should().Be(20);
    }
}
