using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Keeps every refusal recorded, so a test can check what <c>PlaceOrder</c> turned away (R19).</summary>
public sealed class FakeSoldOutLog : ISoldOutLog
{
    private readonly List<SoldOutRefusal> _refusals = [];

    public IReadOnlyList<SoldOutRefusal> Refusals => _refusals;

    public Task RecordAsync(SoldOutRefusal refusal, CancellationToken cancellationToken = default)
    {
        _refusals.Add(refusal);
        return Task.CompletedTask;
    }
}
