namespace Apia.Memory.Branch.Counts;

/// <summary>Commit counts that answer as the ones given.</summary>
public abstract class CommitCountsEnvelope(ICommitCounts inner) : ICommitCounts
{
    public Task<long> Count<T>() => inner.Count<T>();

    public Task Raise(IReadOnlyCollection<Type> entities) => inner.Raise(entities);
}
