namespace CampusCanteen.Domain.Common;

/// <summary>Builds several values that can each fail.</summary>
public static class ResultList
{
    /// <summary>
    /// Creates one value per input with <paramref name="create"/> and stops at the first failure, so a caller never
    /// holds a half-built list. The aggregate roots use it to create their children.
    /// </summary>
    public static Result<IReadOnlyList<TValue>> CreateAll<TInput, TValue>(
        IEnumerable<TInput> inputs,
        Func<TInput, Result<TValue>> create)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(create);

        var values = new List<TValue>();
        foreach (var input in inputs)
        {
            var value = create(input);
            if (value.IsFailure)
            {
                return value.Error;
            }

            values.Add(value.Value);
        }

        return Result<IReadOnlyList<TValue>>.Success(values);
    }
}
