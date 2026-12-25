namespace Apia.Memory.Branch.Counts;

/// <summary>Commit counts that behave as the given ones.</summary>
public abstract class CommitCountsEnvelope(ICommitCounts inner) : ICommitCounts
{
    public Task<long> Count<T>() => inner.Count<T>();

    public Task Raise<T>() => inner.Raise<T>();
}
