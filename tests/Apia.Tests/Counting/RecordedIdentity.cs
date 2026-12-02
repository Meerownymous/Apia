namespace Apia.Tests.Counting;

/// <summary>
/// An identity that writes every entity it resolves an id for into the given list, one entry per
/// resolution. What a test counts is therefore resolutions: work that is done again for every read
/// shows as a count that grows with the reads.
/// </summary>
public sealed class RecordedIdentity<T>(IIdentity<T> inner, List<object> resolved) : IIdentity<T>
    where T : notnull
{
    public Guid Of(T entity)
    {
        resolved.Add(entity);
        return inner.Of(entity);
    }
}
