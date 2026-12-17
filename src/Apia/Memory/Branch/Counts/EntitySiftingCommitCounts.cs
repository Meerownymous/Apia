namespace Apia.Memory.Branch.Counts;

/// <summary>The given commit counts, which raise the counts of the counted entities alone and pass over every other.</summary>
public sealed class EntitySiftingCommitCounts(IReadOnlyCollection<Type> counted, ICommitCounts inner) : ICommitCounts
{
    public Task<long> Count<T>() => inner.Count<T>();

    public Task Raise(IReadOnlyCollection<Type> entities) =>
        inner.Raise(
            entities.Where(counted.Contains)
                .ToList()
        );
}
