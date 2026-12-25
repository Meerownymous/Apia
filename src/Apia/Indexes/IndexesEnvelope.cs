namespace Apia.Indexes;

/// <summary>Indexes that behave as the given ones.</summary>
public abstract class IndexesEnvelope(IIndexes inner) : IIndexes
{
    public IReadOnlyList<EntityIndex<T>> Of<T>() => inner.Of<T>();
}
