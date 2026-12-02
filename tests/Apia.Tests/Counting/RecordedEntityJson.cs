using Apia.File;

namespace Apia.Tests.Counting;

/// <summary>
/// An entity's JSON that writes every entity it was asked to parse into the given list. What a test
/// counts is therefore entities parsed, not milliseconds: a read whose cost grows with everything
/// stored under the type shows as a count that grows with the stored count.
/// </summary>
public sealed class RecordedEntityJson<T>(IEntityJson<T> inner, List<object> parsed)
    : IEntityJson<T> where T : notnull
{
    public T Entity(byte[] body)
    {
        var entity = inner.Entity(body);
        parsed.Add(entity);
        return entity;
    }

    public byte[] Body(T entity) => inner.Body(entity);
}
