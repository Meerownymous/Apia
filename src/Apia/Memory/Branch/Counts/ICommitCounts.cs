namespace Apia.Memory.Branch.Counts;

/// <summary>The numbers of commits, one for each kind of entity.</summary>
public interface ICommitCounts
{
    /// <summary>The number of commits that have written this kind of entity.</summary>
    Task<long> Count<T>();

    /// <summary>Raises the number for this kind of entity by one.</summary>
    Task Raise<T>();
}
