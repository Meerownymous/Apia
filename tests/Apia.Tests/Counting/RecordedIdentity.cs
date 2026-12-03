using Apia.Identity;

namespace Apia.Tests.Counting;

/// <summary>
/// An identity that writes every id it resolves into the given list, one entry per resolution. What a
/// test counts is therefore resolutions: work that is done again for every read shows as a count that
/// grows with the reads.
/// </summary>
public sealed class RecordedIdentity<T>(IIdentity<T> inner, List<Guid> resolved) : IIdentity<T>
{
    public Guid Of(T entity)
    {
        var id = inner.Of(entity);
        resolved.Add(id);
        return id;
    }
}
