namespace Apia.Indexes;

/// <summary>The indexes of entities.</summary>
public interface IIndexes
{
    /// <summary>Indexes of one kind of entity.</summary>
    // Throws ArgumentException if an index is neither a member nor an anonymous object of members.
    IReadOnlyList<EntityIndex<T>> Of<T>();
}
