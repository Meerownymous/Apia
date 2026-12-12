namespace Apia.Indexes;

/// <summary>The indexes of entities.</summary>
public interface IIndexes
{
    /// <summary>
    /// The indexes of an entity, none where none is given; ArgumentException where one is neither a member of the
    /// entity nor an anonymous object of its members.
    /// </summary>
    IReadOnlyList<EntityIndex<T>> Of<T>();
}
