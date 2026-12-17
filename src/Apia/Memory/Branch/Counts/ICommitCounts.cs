namespace Apia.Memory.Branch.Counts;

/// <summary>Counts of the commits that have written each entity.</summary>
public interface ICommitCounts
{
    /// <summary>The number of commits that have written the entity, zero before the first.</summary>
    Task<long> Count<T>();

    /// <summary>Raises the count of each given entity by one for each time it is named.</summary>
    Task Raise(IReadOnlyCollection<Type> entities);
}
