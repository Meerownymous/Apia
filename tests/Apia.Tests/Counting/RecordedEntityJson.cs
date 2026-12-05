using Apia.File;

namespace Apia.Tests.Counting;

/// <summary>An entity's JSON that records the size of every body it parses.</summary>
public sealed class RecordedEntityJson<T>(IEntityJson<T> inner, List<int> parsed) : IEntityJson<T>
{
    public T Entity(byte[] body)
    {
        parsed.Add(body.Length);
        return inner.Entity(body);
    }

    public byte[] Body(T entity) => inner.Body(entity);
}
