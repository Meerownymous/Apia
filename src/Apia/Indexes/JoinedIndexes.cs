namespace Apia.Indexes;

/// <summary>Several indexes as one.</summary>
public sealed class JoinedIndexes(params IIndexes[] given) : IIndexes
{
    public IReadOnlyList<EntityIndex<T>> Of<T>() =>
        given.SelectMany(each => each.Of<T>())
            .ToList();
}
