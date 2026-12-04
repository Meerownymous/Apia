using Apia.File;

namespace Apia.Tests.Counting;

/// <summary>
/// An entity's JSON that writes the size of every body it was asked to parse into the given list, one
/// entry per parse. What a test counts is therefore parses: a read whose cost grows with everything
/// stored under the type shows as a count that grows with the stored count.
/// </summary>
public sealed class RecordedEntityJson<T>(IEntityJson<T> inner, List<int> parsed) : IEntityJson<T>
{
    public T Entity(byte[] body)
    {
        parsed.Add(body.Length);
        return inner.Entity(body);
    }

    public byte[] Body(T entity) => inner.Body(entity);
}
