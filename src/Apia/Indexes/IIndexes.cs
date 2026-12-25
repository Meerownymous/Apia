namespace Apia.Indexes;

/// <summary>Indexes of entities.</summary>
public interface IIndexes
{
    /// <summary>Indexes of one entity.</summary>
    // Throws ArgumentException if an index is neither a member nor an anonymous object of members.
    IReadOnlyList<EntityIndex<T>> Of<T>();
}
