namespace Apia.Indexes;

/// <summary>Indexes where no entity has one.</summary>
public sealed class EmptyIndexes : IIndexes
{
    public IReadOnlyList<EntityIndex<T>> Of<T>() => [];
}
