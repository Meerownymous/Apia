using Apia.Identity;

namespace Apia.Tests.Counting;

/// <summary>An identity that records every id it resolves.</summary>
public sealed class RecordedIdentity<T>(IIdentity<T> inner, List<Guid> resolved) : IIdentity<T>
{
    public Guid Of(T entity)
    {
        var id = inner.Of(entity);
        resolved.Add(id);
        return id;
    }
}
