namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Counts successful saves; can be told to fail the next save with a given error.</summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    /// <summary>When set, the next save returns this error (and is not counted), then the fake works normally again.</summary>
    public Error? NextSaveError { get; set; }

    public void Reset()
    {
    }

    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (NextSaveError is { } error)
        {
            NextSaveError = null;
            return Task.FromResult<Result>(error);
        }

        SaveCount++;
        return Task.FromResult(Result.Success());
    }
}
