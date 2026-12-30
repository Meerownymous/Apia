using Apia.Memory.Store;

namespace Apia.Memory.Branch.Counts;

/// <summary>Reads that get the entities of one kind together with their commit count.</summary>
public interface ICountedReads
{
    /// <summary>Entities that the function reads, given their commit count and store.</summary>
    IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities);
}
