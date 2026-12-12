namespace Apia.Indexes;

/// <summary>Indexes of no entity.</summary>
public sealed class EmptyIndexes : IIndexes
{
    public IReadOnlyList<EntityIndex<T>> Of<T>() => [];
}
