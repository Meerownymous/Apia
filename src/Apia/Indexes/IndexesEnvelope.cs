namespace Apia.Indexes;

/// <summary>Indexes that answer as the ones given.</summary>
public abstract class IndexesEnvelope(IIndexes inner) : IIndexes
{
    public IReadOnlyList<EntityIndex<T>> Of<T>() => inner.Of<T>();
}
