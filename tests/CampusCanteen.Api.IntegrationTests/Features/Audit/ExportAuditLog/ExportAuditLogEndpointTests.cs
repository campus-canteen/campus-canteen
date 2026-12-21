using System.Text;

using CampusCanteen.Api.Features.Audit.ExportAuditLog;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Audit.ExportAuditLog;

/// <summary>The audit log as a CSV download for the administrator (route 68, R45), arranged through the API on Mon 2 Nov.</summary>
[Trait("Rule", "R45")]
public sealed class ExportAuditLogEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly byte[] ByteOrderMark = [0xEF, 0xBB, 0xBF];

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _administrator = null!;
    private HttpClient _manager = null!;

    public async Task InitializeAsync()
    {
        _administrator = await _factory.CreateClientAsAsync(AccountRole.Administrator);
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_ADishCreatedOnMonday_When_ExportingMonday_Then_Returns200AnAttachedCsvWithItsRow()
    {
        var dish = await _manager.CreateMenuItemAsync("Tomato soup", 12.5m);
        var managerId = await _manager.AccountIdAsync();
        var entryId = await _factory.InDatabaseAsync(db => db.AuditEntries.Select(entry => entry.Id).SingleAsync());

        var response = await _administrator.GetAsync(ApiClientExtensions.AuditExport(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.ToString().Should().Be("text/csv; charset=utf-8");
        response.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        response.Content.Headers.ContentDisposition.FileName.Should().Be("campuscanteen-audit-log-2026-11-02-2026-11-02.csv");
        var bytes = await response.Content.ReadAsByteArrayAsync();
        bytes.Take(3).Should().Equal(ByteOrderMark);
        var lines = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Split("\r\n");
        lines[0].Should().Be(string.Join(',', ExportAuditLogResponse.Header));
        lines[1].Should().StartWith($"{entryId},2026-11-02T07:30:00.000Z,DishCreated,{managerId},Manager (SYNTHETIC),");
        lines[1].Should().EndWith($",{dish.Id},Tomato soup,,12.50,,,");
        lines[2].Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(1);
    }

    [Theory]
    [InlineData("?from=2026-11-02")]
    [InlineData("?from=2026-11-03&to=2026-11-02")]
    [InlineData("?from=2026-01-01&to=2027-01-02")]
    public async Task Given_ABadPeriod_When_Exporting_Then_Returns400InvalidPeriod(string queryString)
    {
        var response = await _administrator.GetAsync($"/api/v1/audit/export{queryString}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Audit.InvalidPeriod");
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(0);
    }

    public void Dispose() => _factory.Dispose();
}
