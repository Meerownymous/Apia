namespace Apia.Indexes;

/// <summary>The indexes of entities.</summary>
public interface IIndexes
{
    /// <summary>
    /// The indexes of an entity, which throws ArgumentException where an index is neither a member nor an anonymous
    /// object of members.
    /// </summary>
    IReadOnlyList<EntityIndex<T>> Of<T>();
}
