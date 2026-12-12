namespace Apia.Indexes;

/// <summary>The indexes of all the given ones.</summary>
public sealed class JoinedIndexes(params IIndexes[] given) : IIndexes
{
    public IReadOnlyList<EntityIndex<T>> Of<T>() =>
        given.SelectMany(each => each.Of<T>())
            .ToList();
}
