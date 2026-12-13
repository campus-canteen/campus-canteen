using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="ITakingsReader"/> that returns the days a test gives it inside the range asked for (none by default), and
/// records that range in <see cref="LastRange"/>.
/// </summary>
public sealed class FakeTakingsReader(params DayTakings[] days) : ITakingsReader
{
    public (DateOnly From, DateOnly To)? LastRange { get; private set; }

    public Task<IReadOnlyList<DayTakings>> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        LastRange = (from, to);
        IReadOnlyList<DayTakings> inRange = [.. days.Where(day => day.Date >= from && day.Date <= to).OrderBy(day => day.Date)];
        return Task.FromResult(inRange);
    }
}
