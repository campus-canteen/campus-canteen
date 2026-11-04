namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// Counts successful saves and resets; can be told to fail the next save(s) with a given error. A reset runs
/// <see cref="OnReset"/>, so a test can drop what a failed attempt left in the fakes, as EF Core's change tracker would.
/// </summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly Queue<Error> _saveErrors = new();

    public int SaveCount { get; private set; }

    public int ResetCount { get; private set; }

    public Action? OnReset { get; set; }

    /// <summary>When set, the next save returns this error (and is not counted), then the fake works normally again.</summary>
    public Error? NextSaveError
    {
        get => _saveErrors.Count > 0 ? _saveErrors.Peek() : null;
        set
        {
            _saveErrors.Clear();
            if (value is not null)
            {
                _saveErrors.Enqueue(value);
            }
        }
    }

    /// <summary>The next <paramref name="times"/> saves return <paramref name="error"/>.</summary>
    public void FailNextSaves(Error error, int times)
    {
        for (var i = 0; i < times; i++)
        {
            _saveErrors.Enqueue(error);
        }
    }

    public void Reset()
    {
        ResetCount++;
        OnReset?.Invoke();
    }

    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (_saveErrors.TryDequeue(out var error))
        {
            return Task.FromResult<Result>(error);
        }

        SaveCount++;
        return Task.FromResult(Result.Success());
    }
}
