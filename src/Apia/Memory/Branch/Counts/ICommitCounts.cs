namespace Apia.Memory.Branch.Counts;

/// <summary>Numbers of commits, one for each kind of entity.</summary>
public interface ICommitCounts
{
    /// <summary>Number of commits that wrote this kind of entity.</summary>
    Task<long> Count<T>();

    /// <summary>Raises the number for this kind by one.</summary>
    Task Raise<T>();
}
